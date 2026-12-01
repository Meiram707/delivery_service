// Данные события StatusChanged (ЛР7)
public class StatusChangedEventArgs : EventArgs
{
    public ShipmentStatus OldStatus { get; }
    public ShipmentStatus NewStatus { get; }

    public StatusChangedEventArgs(ShipmentStatus oldStatus, ShipmentStatus newStatus)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }
}
