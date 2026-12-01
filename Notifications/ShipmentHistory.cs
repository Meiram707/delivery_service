// Второй наблюдатель: запоминает события посылок за этот запуск программы
public sealed class ShipmentHistory : IDisposable
{
    private readonly DeliveryService service;
    private readonly Dictionary<string, List<string>> entries = new();

    public ShipmentHistory(DeliveryService service)
    {
        this.service = service;
        service.Dispatched += OnDispatched;
        service.Delivered += OnDelivered;
        service.Cancelled += OnCancelled;
    }

    public IReadOnlyList<string> Of(string id)
    {
        if (entries.TryGetValue(id, out List<string>? list))
            return list;
        return new List<string>();
    }

    private void Add(Shipment s, string text)
    {
        if (!entries.TryGetValue(s.Id, out List<string>? list))
        {
            list = new List<string>();
            entries[s.Id] = list;
        }
        list.Add(text);
    }

    private void OnDispatched(object? sender, DeliveryEventArgs e)
        => Add(e.Shipment, $"в пути (курьер {e.Courier?.Id}, {e.Courier?.Name})");

    private void OnDelivered(object? sender, DeliveryEventArgs e)
        => Add(e.Shipment, "доставлена");

    private void OnCancelled(object? sender, DeliveryEventArgs e)
        => Add(e.Shipment, "отменена");

    public void Dispose()
    {
        service.Dispatched -= OnDispatched;
        service.Delivered -= OnDelivered;
        service.Cancelled -= OnCancelled;
    }
}
