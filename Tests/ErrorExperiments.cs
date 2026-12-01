using System.Text;

// ЛР13, шаг 5: эксперименты с try, catch, finally. Запуск: dotnet run -- --errors
public static class ErrorExperiments
{
    public static void Run()
    {
        // 1) finally и return
        Console.WriteLine($"1) результат: {ReturnFromTry()}");

        // 2) порядок выполнения
        var trace = new StringBuilder();
        try
        {
            trace.Append("try ");
            int.Parse("x");
            trace.Append("после-Parse ");
        }
        catch (FormatException) { trace.Append("catch "); }
        finally { trace.Append("finally"); }
        Console.WriteLine($"2) {trace}");

        // 3) throw; против throw ex;
        Console.WriteLine($"3) throw; → {WhereBorn(keepStack: true)}");
        Console.WriteLine($"3) throw ex; → {WhereBorn(keepStack: false)}");

        // 4) фильтр исключений
        foreach (string id in new[] { "P-7", "X-1" })
        {
            try { throw new NotFoundException("посылка", id); }
            catch (NotFoundException ex) when (ex.Key.StartsWith("P-"))
            { Console.WriteLine($"4) {id}: сработал фильтр"); }
            catch (DeliveryException)
            { Console.WriteLine($"4) {id}: общий catch"); }
        }

        // 5) using при исключении
        try
        {
            using var res = new Noisy("файл");
            throw new IOException("сбой чтения");
        }
        catch (IOException) { Console.WriteLine("5) catch"); }

        // 6) TryParse
        bool ok = int.TryParse("12a", out int n);
        Console.WriteLine($"6) ok = {ok}, n = {n}");

        // 7) исключение в ленивом запросе
        IEnumerable<int> query;
        try
        {
            query = new[] { "1", "x", "3" }.Select(int.Parse);
            Console.WriteLine("7) запрос создан");
        }
        catch (FormatException) { Console.WriteLine("7) ошибка при создании"); query = Enumerable.Empty<int>(); }
        try { Console.WriteLine($"7) сумма = {query.Sum()}"); }
        catch (FormatException) { Console.WriteLine("7) ошибка при Sum"); }

        // 8) исключения файлов
        foreach (string path in new[] { "nope.txt", "nope-dir/nope.txt" })
        {
            try { File.ReadAllText(path); }
            catch (Exception ex)
            { Console.WriteLine($"8) {ex.GetType().Name}, это IOException: {ex is IOException}"); }
        }
    }

    private static string ReturnFromTry()
    {
        try { return "из try"; }
        finally { Console.WriteLine("1) finally"); }
    }

    private static string WhereBorn(bool keepStack)
    {
        try { Rethrow(keepStack); return "?"; }
        catch (Exception ex)
        {
            return ex.StackTrace!.Contains(nameof(Thrower))
                ? "в стеке есть Thrower — место ошибки сохранено"
                : "Thrower в стеке нет — место ошибки потеряно";
        }
    }

    private static void Rethrow(bool keepStack)
    {
        try { Thrower(); }
        catch (Exception ex)
        {
            if (keepStack) throw;
#pragma warning disable CA2200
            throw ex;       // так делать нельзя — здесь намеренно, для эксперимента
#pragma warning restore CA2200
        }
    }

    private static void Thrower() => throw new InvalidOperationException("исходная ошибка");

    private sealed class Noisy : IDisposable
    {
        private readonly string name;
        public Noisy(string name) { this.name = name; Console.WriteLine($"5) открыт {name}"); }
        public void Dispose() => Console.WriteLine($"5) Dispose {name}");
    }
}
