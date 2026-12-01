// Мини-библиотека проверок: то же, что делают xUnit и NUnit, но в 30 строк
public class TestFailedException : Exception
{
    public TestFailedException(string message) : base(message) { }
}

public static class Check
{
    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new TestFailedException($"{what}: ожидалось {expected}, получено {actual}");
    }

    public static void True(bool condition, string what)
    {
        if (!condition)
            throw new TestFailedException($"{what}: условие не выполнено");
    }

    // Проверяет, что действие бросает исключение типа TException, и возвращает его
    public static TException Throws<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException ex)
        {
            return ex;
        }
        catch (Exception ex)
        {
            throw new TestFailedException(
                $"ожидалось {typeof(TException).Name}, получено {ex.GetType().Name}");
        }
        throw new TestFailedException($"ожидалось {typeof(TException).Name}, но исключения не было");
    }
}
