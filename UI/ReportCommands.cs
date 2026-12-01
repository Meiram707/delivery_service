// ЛР12: команды отчётов — отдельно от команд работы с посылками
public static class ReportCommands
{
    public static void Register(ConsoleMenu menu, DeliveryService service, IEnumerable<Courier> couriers)
    {
        menu.Add(new MenuCommand("report", "report <city|status|couriers|top [n]>", "отчёты", 1, a =>
        {
            switch (a[0].ToLowerInvariant())
            {
                case "city":
                    foreach (CityStats c in ShipmentReports.ByCity(service.Shipments))
                        Console.WriteLine($"  {c.City,-10} | {c.Count,2} шт. | {c.TotalKg,5:N1} кг | " +
                                          $"{c.TotalCost,8:N0} тг | в среднем {c.AvgKg:N1} кг");
                    break;

                case "status":
                    foreach (var (status, count) in ShipmentReports.ByStatus(service.Shipments))
                        Console.WriteLine($"  {status,-10} {count}");
                    break;

                case "couriers":
                    foreach (CourierWork w in ShipmentReports.Workload(couriers, service.Shipments))
                        Console.WriteLine($"  {w.Courier.Id} {w.Courier.Name,-7} | посылок {w.Parcels} | " +
                                          $"{w.LoadKg:N1} из {w.Courier.MaxLoadKg} кг | {w.Share:P0}");
                    break;

                case "top":
                    int n = a.Length > 1 ? int.Parse(a[1]) : 3;
                    if (n < 1)
                        throw new ValidationException("n должно быть не меньше 1");
                    int place = 1;
                    foreach (RecipientStats r in ShipmentReports.TopRecipients(service.Shipments, n))
                        Console.WriteLine($"  {place++}. {r.Recipient} — посылок {r.Parcels}, {r.TotalCost:N0} тг");
                    break;

                default:
                    throw new ValidationException(
                        $"неизвестный отчёт «{a[0]}», есть: city, status, couriers, top");
            }
        }));

        menu.Add(new MenuCommand("page", "page <номер> [размер]", "посылки постранично", 1, a =>
        {
            int number = int.Parse(a[0]);
            int size = a.Length > 1 ? int.Parse(a[1]) : 3;
            List<Shipment> all = service.Shipments.ToList();
            foreach (Shipment s in all.Page(number, size))
                Console.WriteLine($"  {s} | {s.Status}");
            Console.WriteLine($"  страница {number} из {all.PageCount(size)}");
        }));

        // ЛР12, шаг 6.2: filter city=Алматы kg=2..9.5
        menu.Add(new MenuCommand("filter", "filter <условие=значение> …",
            "поиск: city, status, kg, days", 1, a =>
        {
            IReadOnlyDictionary<string, string> criteria = ParseCriteria(a);
            List<Shipment> found = ShipmentReports.Filter(service.Shipments, criteria).ToList();
            foreach (Shipment s in found)
                Console.WriteLine($"  {s} | {s.Status}");
            Console.WriteLine($"  найдено: {found.Count}");
        }));
    }

    // "city=Алматы kg=2..9.5" → { city: Алматы, kg: 2..9.5 }; ключи без учёта регистра
    private static Dictionary<string, string> ParseCriteria(string[] args)
    {
        var criteria = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string arg in args)
        {
            string[] parts = arg.Split('=', 2);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new ValidationException($"условие «{arg}» — нужен вид ключ=значение");
            if (!criteria.TryAdd(parts[0], parts[1]))
                throw new ValidationException($"условие «{parts[0]}» указано дважды");
        }
        return criteria;
    }
}
