// Одно уведомление клиенту
public record Notification(DateTime Time, string ShipmentId, string Recipient,
                           string Subject, string Text);

// Канал доставки уведомлений. Accepts по умолчанию принимает всё (метод по умолчанию, C# 8)
public interface INotificationChannel
{
    string Name { get; }

    bool Accepts(Notification n) => true;

    void Send(Notification n);
}
