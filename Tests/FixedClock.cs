// «Остановленные» часы для тестов: время меняется только через Advance
public class FixedClock : IClock
{
    public DateTime Now { get; private set; }

    public FixedClock(DateTime start)
    {
        Now = start;
    }

    public void Advance(TimeSpan delta) => Now += delta;
}
