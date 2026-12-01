// Данные событий Dispatched, Delivered, Cancelled
public class DeliveryEventArgs : EventArgs
{
    public Shipment Shipment { get; }
    public Courier? Courier { get; }

    public DeliveryEventArgs(Shipment shipment, Courier? courier)
    {
        Shipment = shipment;
        Courier = courier;
    }
}

// Данные события LoadWarning: курьер загружен слишком сильно
public class CourierLoadEventArgs : EventArgs
{
    public Courier Courier { get; }
    public decimal LoadKg { get; }
    public decimal Share => LoadKg / Courier.MaxLoadKg;

    public CourierLoadEventArgs(Courier courier, decimal loadKg)
    {
        Courier = courier;
        LoadKg = loadKg;
    }
}
