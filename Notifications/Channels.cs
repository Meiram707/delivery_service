// SMS: только короткий текст, без темы
public class SmsChannel : INotificationChannel
{
    public const int MaxLength = 70;

    private readonly TextWriter output;

    public SmsChannel(TextWriter output)
    {
        this.output = output;
    }

    public string Name => "SMS";

    public bool Accepts(Notification n) => n.Text.Length <= MaxLength;

    public void Send(Notification n)
        => output.WriteLine($"{n.Time:HH:mm} SMS → {n.Recipient}: {n.Text}");
}

// E-mail: принимает всё (правило из интерфейса)
public class EmailChannel : INotificationChannel
{
    private readonly TextWriter output;

    public EmailChannel(TextWriter output)
    {
        this.output = output;
    }

    public string Name => "EMAIL";

    public void Send(Notification n)
        => output.WriteLine($"{n.Time:HH:mm} EMAIL → {n.Recipient}: [{n.Subject}] {n.Text}");
}
