public abstract class Shipment : IPayable, IComparable<Shipment>, IEntity
{
    public const decimal MaxWeightKg = 30;
    public const string NumberPrefix = "TRK-";     // R2: номер посылки = префикс + 4 цифры
    private const int NumberDigits = 4;

    private static int count = 0;
    public static int Count => count;

    public string TrackingNumber { get; private set; }   // ЛР10: было { get; }
    public string Id => TrackingNumber;                   // ЛР10: реализация IEntity
    public string Recipient { get; }
    public string City { get; }
    public decimal WeightKg { get; }
    public int DistanceKm { get; }
    public string? CourierId { get; private set; }        // ЛР10: кто везёт посылку

    protected Shipment(string recipient, string city, decimal weightKg, int distanceKm)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            throw new ArgumentException("не указан получатель", nameof(recipient));
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("не указан город", nameof(city));
        if (weightKg <= 0 || weightKg > MaxWeightKg)
            throw new ArgumentOutOfRangeException(nameof(weightKg),
                $"вес {weightKg} кг вне диапазона (0; {MaxWeightKg}]");
        if (distanceKm < 0)
            throw new ArgumentOutOfRangeException(nameof(distanceKm),
                "расстояние не может быть отрицательным");
        count++;
        TrackingNumber = NumberPrefix + count.ToString($"D{NumberDigits}");
        Recipient = recipient;
        City = city;
        WeightKg = weightKg;
        DistanceKm = distanceKm;
    }

    public abstract string TypeName { get; }
    public abstract decimal CalculateCost();

    // R3 (ЛР14): общая «линейная» часть тарифа — ставка + за килограмм + за километр — в одном месте.
    // protected: нужна наследникам, снаружи видна только итоговая CalculateCost
    protected decimal LinearCost(decimal baseRate, decimal perKg, decimal perKm)
        => baseRate + perKg * WeightKg + perKm * DistanceKm;
    public abstract int EstimateDays();
    public virtual string GetNote() => "";

    // R1 (ЛР14): необязательные данные вида посылки. Каждый вид сам говорит, есть ли они у него,
    // поэтому хранилища (CSV, JSON) не проверяют тип через is / switch. У видов без них — null
    public virtual decimal? OptionalDeclaredValue => null;
    public virtual string? OptionalCountry => null;
    public string Title => $"Доставка {TrackingNumber} ({TypeName}, {City})";

    public int CompareTo(Shipment? other)
    {
        if (other is null) return 1;
        return CalculateCost().CompareTo(other.CalculateCost());
    }

    public ShipmentStatus Status { get; private set; } = ShipmentStatus.Created;
    public event EventHandler<StatusChangedEventArgs>? StatusChanged;

    public void ChangeStatus(ShipmentStatus newStatus)
    {
        if (newStatus == Status) return;
        if (newStatus < Status)
            throw new InvalidOperationException(
                $"{TrackingNumber}: нельзя сменить статус {Status} → {newStatus}");
        ShipmentStatus old = Status;
        Status = newStatus;
        OnStatusChanged(new StatusChangedEventArgs(old, newStatus));
    }


    public void Dispatch(string courierId)
    {
        if (Status != ShipmentStatus.Created)
            throw new InvalidOperationException(
                $"{TrackingNumber}: отправить можно только оформленную посылку, сейчас {Status}");
        CourierId = courierId;
        ChangeStatus(ShipmentStatus.InTransit);
    }

    public void Restore(string trackingNumber, ShipmentStatus status, string? courierId)
    {
        if (!TryParseNumber(trackingNumber, out int number))
            throw new ArgumentException($"неверный номер «{trackingNumber}»", nameof(trackingNumber));
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), $"неизвестный статус {status}");
        TrackingNumber = trackingNumber;
        Status = status;
        CourierId = courierId;
        if (number > count)
            count = number;          // следующая новая посылка получит номер после максимального
    }

    private static bool TryParseNumber(string text, out int number)
    {
        number = 0;
        return text.Length == NumberPrefix.Length + NumberDigits && text.StartsWith(NumberPrefix)
            && int.TryParse(text[NumberPrefix.Length..], out number) && number > 0;
    }

    protected virtual void OnStatusChanged(StatusChangedEventArgs e)
        => StatusChanged?.Invoke(this, e);

    public override string ToString()
        => $"{TrackingNumber} | {TypeName,-9} | {City,-10} | {WeightKg,4:0.0} кг | " +
           $"{CalculateCost(),7:N0} тг | {EstimateDays()} дн.{GetNote()}";
}
