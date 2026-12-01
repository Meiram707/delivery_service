using System.Globalization;
using System.Text;

// ЛР13: команды работы с файлами
public static class FileCommands
{
    public static void Register(ConsoleMenu menu, DeliveryService service)
    {
        // import <файл> [--strict]: CSV или JSON — по расширению файла
        menu.Add(new MenuCommand("import", "import <файл> [--strict]", "импорт посылок из CSV или JSON", 1, a =>
        {
            bool strict = false;
            foreach (string flag in a.Skip(1))
            {
                if (!flag.Equals("--strict", StringComparison.OrdinalIgnoreCase))
                    throw new ValidationException($"неизвестный флаг «{flag}», есть: --strict");
                strict = true;
            }

            ImportResult result;
            try
            {
                using var reader = new StreamReader(a[0], Encoding.UTF8);
                result = Path.GetExtension(a[0]).Equals(".json", StringComparison.OrdinalIgnoreCase)
                    ? ShipmentJson.Read(reader, a[0])
                    : ShipmentCsv.Read(reader, a[0]);
            }                                              // здесь reader уже закрыт — даже если Read бросил исключение
            catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                throw new NotFoundException("файл", a[0], ex);
            }
            catch (UnauthorizedAccessException ex)         // например, вместо файла указана папка
            {
                throw new ValidationException($"нет доступа к «{a[0]}»", ex);
            }

            foreach (DataFormatException e in result.Errors)
                Console.WriteLine($"  пропущено: {e.Message}");
            int added = ShipmentCsv.Apply(service, result, strict);
            Console.WriteLine($"  импортировано {added} из {result.Total}, ошибок {result.Errors.Count}");
        }));

        // export <city|status|json> <файл>
        menu.Add(new MenuCommand("export", "export <city|status|json> <файл>", "отчёт или посылки в файл", 2, a =>
        {
            IEnumerable<string> lines = a[0].ToLowerInvariant() switch
            {
                "city" => ShipmentReports.ByCity(service.Shipments)
                    .Select(c => string.Join(';', c.City, c.Count, Inv(c.TotalKg), Inv(c.TotalCost)))
                    .Prepend("city;count;kg;cost"),
                // TODO В (выполнено): заголовок "status;count" и строки из ShipmentReports.ByStatus
                "status" => ShipmentReports.ByStatus(service.Shipments)
                    .Select(p => string.Join(';', p.Key, p.Value))
                    .Prepend("status;count"),
                // ★ бонус: все посылки одним JSON-документом
                "json" => new[] { ShipmentJson.Write(service.Shipments) },
                _ => throw new ValidationException($"неизвестный отчёт «{a[0]}», есть: city, status, json"),
            };
            SafeFile.WriteAllLines(a[1], lines);
            Console.WriteLine($"  сохранено: {Path.GetFullPath(a[1])}");
        }));

        // проверка журнала: команда, которая всегда «ломается»
        menu.Add(new MenuCommand("crash", "crash", "проверка журнала ошибок", 0, _ =>
            throw new InvalidOperationException("проверка журнала", new IOException("диск недоступен"))));

        // ЛР13, шаг 6.3: log [n] — последние n записей журнала
        menu.Add(new MenuCommand("log", "log [n]", "последние записи журнала ошибок", 0, a =>
        {
            int n = a.Length > 0 ? int.Parse(a[0]) : 5;
            if (n < 1)
                throw new ValidationException("n должно быть не меньше 1");
            List<string> entries = menu.Log?.LastEntries(n) ?? new List<string>();
            if (entries.Count == 0)
                Console.WriteLine("  журнал пуст");
            foreach (string entry in entries)
                Console.WriteLine($"  {entry}");
        }));
    }

    // числа в файле — всегда с точкой
    private static string Inv(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
