// Сервис: правила, которым нужны несколько объектов (посылка + курьер + загрузка).
// ЛР11: стратегия выбора курьера и события. Сервис не знает, кто его слушает.
public class DeliveryService
{
    public const decimal LoadWarningShare = 0.8m;

    private readonly IRepository<Shipment> shipments;
    private readonly IRepository<Courier> couriers;
    private readonly Action<string> log;
    private ICourierSelector selector = new FirstFitSelector();

    public event EventHandler<DeliveryEventArgs>? Dispatched;
    public event EventHandler<DeliveryEventArgs>? Delivered;
    public event EventHandler<DeliveryEventArgs>? Cancelled;
    public event EventHandler<CourierLoadEventArgs>? LoadWarning;

    public DeliveryService(IRepository<Shipment> shipments, IRepository<Courier> couriers,
                           Action<string>? log = null)
    {
        this.shipments = shipments;
        this.couriers = couriers;
        this.log = log ?? (_ => { });
    }

    public ICourierSelector Selector
    {
        get => selector;
        set => selector = value ?? throw new ArgumentNullException(nameof(value));
    }

    public IReadOnlyList<Shipment> Shipments => shipments.All;
    public IReadOnlyList<Courier> Couriers => couriers.All;

    public Shipment Register(Shipment s)
    {
        shipments.Add(s);
        s.StatusChanged += OnStatusChanged;
        return s;
    }

    public Shipment Find(string id) => shipments.Get(id);

    public void Send(string shipmentId, string courierId)
    {
        Shipment s = shipments.Get(shipmentId);
        Courier c = couriers.Get(courierId);
        if (s.City != c.City)
            throw new DeliveryException(
                $"курьер {c.Id} работает в городе {c.City}, а посылка {s.Id} — в {s.City}");
        decimal load = CurrentLoad(c.Id);
        if (load + s.WeightKg > c.MaxLoadKg)
            throw new CourierOverloadedException(c, load, s.WeightKg);
        s.Dispatch(c.Id);                       // статус проверяет сама посылка
        Dispatched?.Invoke(this, new DeliveryEventArgs(s, c));

        decimal newLoad = load + s.WeightKg;
        if (newLoad >= c.MaxLoadKg * LoadWarningShare)
            LoadWarning?.Invoke(this, new CourierLoadEventArgs(c, newLoad));
    }

    // Курьеры города посылки, которым она помещается
    public List<CourierLoad> Candidates(Shipment s)
        => couriers.All
            .Where(c => c.City == s.City)
            .Select(c => new CourierLoad(c, CurrentLoad(c.Id)))
            .Where(c => c.FreeKg >= s.WeightKg)
            .ToList();

    // Курьера выбирает стратегия; все проверки остаются в Send
    public Courier SendAuto(string shipmentId)
    {
        Shipment s = shipments.Get(shipmentId);
        List<CourierLoad> candidates = Candidates(s);
        if (candidates.Count == 0)
            throw new NoCourierAvailableException(s);
        Courier chosen = Selector.Choose(candidates).Courier;
        Send(s.Id, chosen.Id);
        return chosen;
    }

    public void Deliver(string shipmentId)
    {
        Shipment s = shipments.Get(shipmentId);
        if (s.Status != ShipmentStatus.InTransit)
            throw new InvalidOperationException(
                $"{s.Id}: доставить можно только посылку в пути, сейчас {s.Status}");
        Courier? courier = s.CourierId == null ? null : couriers.FindOrNull(s.CourierId);
        s.ChangeStatus(ShipmentStatus.Delivered);
        Delivered?.Invoke(this, new DeliveryEventArgs(s, courier));
    }

    public void Cancel(string shipmentId)
    {
        Shipment s = shipments.Get(shipmentId);
        if (s.Status != ShipmentStatus.Created)
            throw new InvalidOperationException($"{s.Id}: посылка уже {s.Status}, отменить нельзя");
        shipments.Remove(s.Id);
        s.StatusChanged -= OnStatusChanged;
        log($"{s.Id}: отменена");
        Cancelled?.Invoke(this, new DeliveryEventArgs(s, null));
    }

    // Сколько килограммов курьер везёт прямо сейчас
    public decimal CurrentLoad(string courierId)
        => shipments.All
            .Where(s => s.CourierId == courierId && s.Status == ShipmentStatus.InTransit)
            .Sum(s => s.WeightKg);

    private void OnStatusChanged(object? sender, StatusChangedEventArgs e)
    {
        if (sender is Shipment s)
            log($"{s.Id}: {e.OldStatus} → {e.NewStatus}");
    }
}
