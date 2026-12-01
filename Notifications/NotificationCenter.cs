// Наблюдатель: подписан на события сервиса и раздаёт уведомления каналам.
// Сервис не знает ни о центре, ни о каналах.
public class NotificationCenter : IDisposable
{
    private readonly DeliveryService service;
    private readonly List<INotificationChannel> channels;
    private readonly IClock clock;
    private readonly Action<string> log;
    private readonly Dictionary<string, int> sent = new();

    public NotificationCenter(DeliveryService service, IEnumerable<INotificationChannel> channels,
                              IClock clock, Action<string>? log = null)
    {
        this.service = service;
        this.channels = channels.ToList();
        this.clock = clock;
        this.log = log ?? (_ => { });
        foreach (INotificationChannel ch in this.channels)
            sent[ch.Name] = 0;

        service.Dispatched += OnDispatched;
        service.Delivered += OnDelivered;
        service.Cancelled += OnCancelled;
    }

    public IReadOnlyDictionary<string, int> SentByChannel => sent;

    public int Failed { get; private set; }

    private void OnDispatched(object? sender, DeliveryEventArgs e)
        => Publish(e.Shipment, "Посылка в пути",
            $"{e.Shipment.Id}: передана курьеру {e.Courier?.Name}, " +
            $"срок доставки {e.Shipment.EstimateDays()} дн.");

    private void OnDelivered(object? sender, DeliveryEventArgs e)
        => Publish(e.Shipment, "Посылка доставлена",
            $"{e.Shipment.Id}: доставлена. Стоимость {e.Shipment.CalculateCost():N0} тг. " +
            "Спасибо, что выбрали нашу службу!");

    private void OnCancelled(object? sender, DeliveryEventArgs e)
        => Publish(e.Shipment, "Заказ отменён", $"{e.Shipment.Id}: оформление отменено");

    private void Publish(Shipment s, string subject, string text)
    {
        var n = new Notification(clock.Now, s.Id, s.Recipient, subject, text);
        foreach (INotificationChannel ch in channels)
        {
            if (!ch.Accepts(n))
                continue;
            try
            {
                ch.Send(n);
                sent[ch.Name]++;
            }
            catch (IOException ex)          // ожидаемый сбой канала; остальные каналы работают
            {
                Failed++;
                log($"канал {ch.Name} недоступен: {ex.Message}");
            }
        }
    }

    // Отписка теми же методами, которыми подписывались
    public void Dispose()
    {
        service.Dispatched -= OnDispatched;
        service.Delivered -= OnDelivered;
        service.Cancelled -= OnCancelled;
    }
}
