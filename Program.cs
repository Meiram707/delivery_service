using System.Globalization;

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = new CultureInfo("ru-RU");

// ЛР13: журнал непредвиденных ошибок
var log = new ErrorLog("logs/errors.log");

try
{
    // Режим самопроверки: dotnet run -- --test
    if (args.Length > 0 && args[0] == "--test")
    {
        Console.WriteLine("=== Самопроверка ===");
        return SelfTests.RunAll(Console.Out) == 0 ? 0 : 1;
    }

    // ЛР12: эксперименты с отложенным выполнением LINQ: dotnet run -- --linq
    if (args.Length > 0 && args[0] == "--linq")
    {
        LinqExperiments.Run();
        return 0;
    }

    // ЛР13: эксперименты с исключениями: dotnet run -- --errors
    if (args.Length > 0 && args[0] == "--errors")
    {
        ErrorExperiments.Run();
        return 0;
    }

    // ЛР14: карта проекта — диаграмма Mermaid и замечания (строки %% — комментарии Mermaid)
    if (args.Length > 0 && args[0] == "--map")
    {
        List<Type> types = ProjectMap.ProjectTypes(typeof(Program).Assembly, ProjectMap.ServiceTypes);
        Console.Write(ProjectMap.ToMermaid(types));
        foreach (string warning in ProjectMap.Warnings(types))
            Console.WriteLine($"%% {warning}");
        return 0;
    }

    string dataDir = "data";
    Directory.CreateDirectory(dataDir);
    string logPath = Path.Combine(dataDir, "status.log");
    string dbPath = Path.Combine(dataDir, "shipments.db.csv");
    IShipmentStore store = new CsvShipmentStore(dbPath);

    var shipmentRepo = new InMemoryRepository<Shipment>("посылка");
    var courierRepo = new InMemoryRepository<Courier>("курьер");
    foreach (Courier c in DemoData.Couriers()) courierRepo.Add(c);

    var service = new DeliveryService(shipmentRepo, courierRepo,
        line => File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}"));

    var strategies = new Dictionary<string, ICourierSelector>(StringComparer.OrdinalIgnoreCase);
    foreach (ICourierSelector sel in new ICourierSelector[]
    {
        new FirstFitSelector(),
        new LeastLoadedSelector(),
        new DelegateSelector("free", list => list.MaxBy(x => x.FreeKg)!),
    })
        strategies.Add(sel.Name, sel);

    using var outbox = new StreamWriter(Path.Combine(dataDir, "outbox.txt"), append: true) { AutoFlush = true };
    using var notifications = new NotificationCenter(service,
        new INotificationChannel[] { new SmsChannel(outbox), new EmailChannel(outbox) },
        new SystemClock(),
        message => Console.WriteLine($" ⚠ {message}"));
    using var history = new ShipmentHistory(service);

    service.LoadWarning += (_, e) =>
        Console.WriteLine($" ⚠ курьер {e.Courier.Id} загружен на {e.Share:P0} ({e.LoadKg:0.0} из {e.Courier.MaxLoadKg:0} кг)");

    LoadResult<Shipment> loaded = store.Load();
    foreach (Shipment s in loaded.Items) service.Register(s);
    foreach (string error in loaded.Errors) Console.WriteLine($" ✗ {error}");
    if (shipmentRepo.Count == 0)
    {
        foreach (Shipment s in DemoData.Shipments()) service.Register(s);
        Console.WriteLine($"Первый запуск: созданы демонстрационные посылки ({shipmentRepo.Count})");
    }
    else
        Console.WriteLine($"Загружено посылок: {shipmentRepo.Count}, ошибок: {loaded.Errors.Count}");


    bool scripted = args.Length > 0;
    using TextReader input = scripted ? new StreamReader(args[0]) : Console.In;
    var menu = new ConsoleMenu(input, Console.Out, echo: scripted) { Log = log };   // R4: Log задаётся при создании
    DeliveryCommands.Register(menu, service, history);
    ReportCommands.Register(menu, service, courierRepo.All);   // ЛР12: report, page, filter
    FileCommands.Register(menu, service);                       // ЛР13: import, export, crash, log

    menu.Add(new MenuCommand("strategy", "strategy [first|least|free]", "стратегия выбора курьера", 0, a =>
    {
        if (a.Length > 0)
        {
            if (!strategies.TryGetValue(a[0], out ICourierSelector? selector))
                throw new ValidationException(
                    $"неизвестная стратегия «{a[0]}», есть: {string.Join(", ", strategies.Keys)}");
            service.Selector = selector;
        }
        Console.WriteLine($"  стратегия: {service.Selector.Name} (есть: {string.Join(", ", strategies.Keys)})");
    }));

    menu.Add(new MenuCommand("channels", "channels", "каналы уведомлений", 0, _ =>
    {
        foreach (KeyValuePair<string, int> pair in notifications.SentByChannel)
            Console.WriteLine($"  {pair.Key,-6} отправлено {pair.Value}");
        Console.WriteLine($"  сбоев: {notifications.Failed}");
    }));

    Console.WriteLine("Служба доставки. Команды — help, выход — exit");
    menu.Run();

    if (loaded.Errors.Count > 0 && File.Exists(dbPath))
    {
        File.Copy(dbPath, dbPath + ".bak", overwrite: true);
        Console.WriteLine($"Были ошибки загрузки, резервная копия: {dbPath}.bak");
    }
    store.Save(service.Shipments);
    Console.WriteLine($"Сохранено посылок: {service.Shipments.Count}");
    return 0;
}
catch (Exception ex)
{
    log.Write(ex);
    Console.Error.WriteLine($"Программа остановлена: {ex.Message}");
    return 1;
}
