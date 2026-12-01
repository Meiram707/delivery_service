// ЛР12, шаг 5: эксперименты с отложенным выполнением. Запуск: dotnet run -- --linq
public static class LinqExperiments
{
    public static void Run()
    {
        var numbers = new List<int> { 1, 2, 3 };
        int calls = 0;
        IEnumerable<int> query = numbers.Where(n => { calls++; return n > 1; });
        Console.WriteLine($"1) после объявления: calls = {calls}");

        numbers.Add(4);
        Console.WriteLine($"2) Count = {query.Count()}, calls = {calls}");
        Console.WriteLine($"3) ещё раз: Count = {query.Count()}, calls = {calls}");

        List<int> snapshot = query.ToList();
        numbers.Add(5);
        Console.WriteLine($"4) snapshot = {snapshot.Count}, query = {query.Count()}, calls = {calls}");

        try
        {
            foreach (int n in numbers)
                if (n == 2) numbers.Remove(n);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"5) {ex.GetType().Name}");
        }

        try
        {
            var byCity = DemoData.Shipments().ToDictionary(s => s.City);
            Console.WriteLine($"6) городов: {byCity.Count}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"6) {ex.GetType().Name}");
        }

        var empty = new List<string>();
        Console.WriteLine($"7) FirstOrDefault = {empty.FirstOrDefault() ?? "null"}");
        try
        {
            Console.WriteLine(empty.First());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"8) {ex.GetType().Name}");
        }
    }
}
