// Источник текущего времени: настоящие часы в программе, «остановленные» в тестах
public interface IClock
{
    DateTime Now { get; }
}

public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
