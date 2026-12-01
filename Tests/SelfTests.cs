public static class SelfTests
{
    public static int RunAll(TextWriter output)
    {
        (string Name, Action Body)[] tests =
        {
            ("Стоимость стандартной посылки",           StandardCost),
            ("Вес больше 30 кг — исключение",            OverweightThrows),
            ("Хрупкая без ценности — исключение",        FragileWithoutValueThrows),
            ("Репозиторий: Get неизвестного id",         RepositoryGetMissing),
            ("CSV: номер, статус и курьер сохраняются",  RecordRoundTrip),
            ("Курьер не берёт больше своего лимита",     CourierOverload),
            ("Доставить можно только посылку в пути",    DeliverRequiresInTransit),
            ("Репозиторий: дубль id — исключение",       RepositoryDuplicateThrows),
            ("Нельзя отменить посылку в пути",           CancelInTransitThrows),
            ("Курьер из другого города",                 CourierOtherCity),
            ("CSV: неизвестный статус в записи",         RecordUnknownStatus),
            ("Стратегия first: первый подходящий",       FirstFitChoosesFirst),
            ("Стратегия least: наименее загруженный",    LeastLoadedChoosesEmpty),
            ("Авто: нет курьера в городе",               AutoNoCourier),
            ("Стратегия-лямбда free: больше всего места", DelegateSelectorFree),
            ("Событие Dispatched: посылка и курьер",     DispatchedEventArgs),
            ("SMS не принимает длинный текст",           SmsRejectsLongText),
            ("Уведомления: время из часов, каналы",      NotificationsFlow),
            ("Сбой канала не мешает остальным",          BrokenChannelIsolated),
            ("После Dispose уведомлений нет",            DisposeUnsubscribes),
            ("Обратный порядок: ReverseComparer",        ReverseComparerWorks),
            ("Предупреждение о загрузке с 80 %",         LoadWarningAt80Percent),
            ("История: отправка и доставка",             HistoryDispatchAndDeliver),
            ("История переживает отмену",                HistorySurvivesCancel),

            // ЛР12
            ("Страницы: Page и PageCount",                PagesOfSeven),
            ("Диапазон: границы включены",                RangeBounds),
            ("CountByKey: подсчёт по ключу",              CountByKeyWorks),
            ("Отчёт по городам: группировка и суммы",     ReportByCity),
            ("Загрузка: курьер без посылок в отчёте",     ReportWorkload),
            ("Фильтр: город и вес",                       FilterCityAndWeight),
            ("Фильтр: неизвестное условие",               FilterUnknownCriterion),
            ("Топ получателей: сумма и порядок",          TopRecipientsSumAndOrder),
            ("★ ChunkBy: как Enumerable.Chunk",           ChunkByMatchesChunk),

            // ЛР13
            ("Исключения: иерархия и поля",               ErrorHierarchy),
            ("Журнал: тип, причина и стек",               ErrorLogWrites),
            ("Импорт: плохие строки собираются",          ImportCollectsErrors),
            ("Импорт: нужен заголовок",                   ImportNeedsHeader),
            ("SafeFile: сбой не портит старый файл",      SafeWriteKeepsOld),
            ("Импорт: повтор строки",                     ImportRepeatedLine),
            ("Импорт --strict: при ошибке ничего",        StrictImportRollsBack),
            ("Импорт --strict: без ошибок все",           StrictImportAddsAll),
            ("★ JSON: туда и обратно",                    JsonRoundTrip),

            // ЛР14
            ("Карта: наследование",                       MapInheritance),
            ("Карта: интерфейсы и связи",                 MapInterfaces),
            ("Карта: замечания",                          MapWarnings),
            ("Хранилища: все виды посылок (R1)",         StoresKeepAllKinds),
            ("Меню: внутренняя ошибка уходит в журнал (R5)", MenuLogsInternalErrors),
            ("Событие Dispatched: только после успеха",   DispatchedOnlyAfterSuccess),
        };

        int failed = 0;
        foreach ((string name, Action body) in tests)
        {
            try
            {
                body();
                output.WriteLine($"  + {name}");
            }
            catch (TestFailedException ex)
            {
                failed++;
                output.WriteLine($"  - {name}: {ex.Message}");
            }
            catch (Exception ex)
            {
                failed++;
                output.WriteLine($"  - {name}: {ex.GetType().Name}: {ex.Message}");
            }
        }
        output.WriteLine($"Тестов: {tests.Length}, пройдено: {tests.Length - failed}, " +
                         $"провалено: {failed}");
        return failed;
    }

    // ---------- ЛР10 ----------

    private static void StandardCost()
    {
        var s = new StandardShipment("Айгерим", "Алматы", 2.5m, 1200);
        Check.Equal(3100m, s.CalculateCost(), "стоимость");
    }

    private static void OverweightThrows()
    {
        Check.Throws<ArgumentOutOfRangeException>(
            () => new StandardShipment("Арман", "Семей", 45, 1000));
    }

    private static void FragileWithoutValueThrows()
    {
        var ex = Check.Throws<ArgumentOutOfRangeException>(
            () => new FragileShipment("Асель", "Шымкент", 4.0m, 1460, 0));
        Check.Equal("declaredValue", ex.ParamName, "имя параметра");
    }

    private static void RepositoryGetMissing()
    {
        var repo = new InMemoryRepository<Courier>("курьер");
        var ex = Check.Throws<EntityNotFoundException>(() => repo.Get("C-99"));
        Check.Equal("C-99", ex.Id, "id в исключении");
    }

    private static void RecordRoundTrip()
    {
        var original = new FragileShipment("Жанна", "Алматы", 2.5m, 1200, 40000);
        original.Dispatch("C-01");
        string record = ShipmentCsv.ToRecord(original);
        Shipment loaded = ShipmentCsv.ParseRecord(record, 1);
        Check.Equal(original.TrackingNumber, loaded.TrackingNumber, "номер");
        Check.Equal(ShipmentStatus.InTransit, loaded.Status, "статус");
        Check.Equal("C-01", loaded.CourierId, "курьер");
        Check.Equal(original.CalculateCost(), loaded.CalculateCost(), "стоимость");
    }

    // C-01 (Алматы, 10 кг) и C-04 (Алматы, 12 кг)
    private static DeliveryService NewService(out InMemoryRepository<Shipment> shipments)
    {
        shipments = new InMemoryRepository<Shipment>("посылка");
        var couriers = new InMemoryRepository<Courier>("курьер");
        couriers.Add(new Courier("C-01", "Бекзат", "Алматы", 10));
        couriers.Add(new Courier("C-04", "Ержан", "Алматы", 12));
        return new DeliveryService(shipments, couriers);
    }

    private static void CourierOverload()
    {
        DeliveryService service = NewService(out _);
        Shipment a = service.Register(new StandardShipment("Айгерим", "Алматы", 6m, 100));
        Shipment b = service.Register(new StandardShipment("Ильяс", "Алматы", 5m, 100));
        service.Send(a.Id, "C-01");
        var ex = Check.Throws<CourierOverloadedException>(() => service.Send(b.Id, "C-01"));
        Check.Equal(4m, ex.FreeKg, "свободно кг");
        Check.Equal(ShipmentStatus.Created, b.Status, "статус b не изменился");
    }

    private static void DeliverRequiresInTransit()
    {
        DeliveryService service = NewService(out _);
        Shipment s = service.Register(new ExpressShipment("Ильяс", "Алматы", 0.8m, 1200));
        Check.Throws<InvalidOperationException>(() => service.Deliver(s.Id));
    }

    private static void RepositoryDuplicateThrows()
    {
        var repo = new InMemoryRepository<Courier>("курьер");
        repo.Add(new Courier("C-01", "Бекзат", "Алматы", 10));
        Check.Throws<DeliveryException>(
            () => repo.Add(new Courier("C-01", "Другой", "Шымкент", 5)));
        Check.Equal(1, repo.Count, "количество после дубля");
    }

    private static void CancelInTransitThrows()
    {
        DeliveryService service = NewService(out InMemoryRepository<Shipment> shipments);
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        service.Send(s.Id, "C-01");
        Check.Throws<InvalidOperationException>(() => service.Cancel(s.Id));
        Check.True(shipments.FindOrNull(s.Id) != null, "посылка осталась в репозитории");
    }

    private static void CourierOtherCity()
    {
        DeliveryService service = NewService(out _);
        Shipment s = service.Register(new StandardShipment("Асель", "Шымкент", 2m, 100));
        var ex = Check.Throws<DeliveryException>(() => service.Send(s.Id, "C-01"));
        Check.True(ex.Message.Contains("Алматы"), "в сообщении есть город курьера");
    }

    private static void RecordUnknownStatus()
    {
        var ex = Check.Throws<InvalidOrderLineException>(
            () => ShipmentCsv.ParseRecord("TRK-0001;Lost;-;Стандарт;Ильяс;Алматы;1.0;100", 7));
        Check.Equal(7, ex.LineNumber, "номер строки");
    }

    // ---------- ЛР11: стратегии ----------

    private static void FirstFitChoosesFirst()
    {
        DeliveryService service = NewService(out _);
        Shipment a = service.Register(new StandardShipment("Айгерим", "Алматы", 6m, 100));
        Shipment b = service.Register(new StandardShipment("Ильяс", "Алматы", 1m, 100));
        service.Send(a.Id, "C-01");
        Courier chosen = service.SendAuto(b.Id);
        Check.Equal("C-01", chosen.Id, "курьер по стратегии first");
    }

    private static void LeastLoadedChoosesEmpty()
    {
        DeliveryService service = NewService(out _);
        service.Selector = new LeastLoadedSelector();
        Shipment a = service.Register(new StandardShipment("Айгерим", "Алматы", 6m, 100));
        Shipment b = service.Register(new StandardShipment("Ильяс", "Алматы", 1m, 100));
        service.Send(a.Id, "C-01");
        Courier chosen = service.SendAuto(b.Id);
        Check.Equal("C-04", chosen.Id, "курьер по стратегии least");
        Check.Equal(ShipmentStatus.InTransit, b.Status, "статус");
    }

    private static void AutoNoCourier()
    {
        DeliveryService service = NewService(out _);
        Shipment s = service.Register(new StandardShipment("Асель", "Шымкент", 2m, 100));
        var ex = Check.Throws<NoCourierAvailableException>(() => service.SendAuto(s.Id));
        Check.Equal("Шымкент", ex.City, "город в исключении");
        Check.Equal(ShipmentStatus.Created, s.Status, "статус не изменился");
    }

    private static void DelegateSelectorFree()
    {
        var c1 = new Courier("C-01", "Бекзат", "Алматы", 10);
        var c4 = new Courier("C-04", "Ержан", "Алматы", 12);
        var candidates = new List<CourierLoad> { new CourierLoad(c1, 2.5m), new CourierLoad(c4, 3m) };
        ICourierSelector free = new DelegateSelector("free", list => list.MaxBy(c => c.FreeKg)!);
        Check.Equal("C-04", free.Choose(candidates).Courier.Id, "free");
        Check.Equal("C-01", new LeastLoadedSelector().Choose(candidates).Courier.Id, "least");
    }

    // ---------- ЛР11: события ----------

    private static void DispatchedEventArgs()
    {
        DeliveryService service = NewService(out _);
        var received = new List<DeliveryEventArgs>();
        service.Dispatched += (sender, e) => received.Add(e);
        Shipment a = service.Register(new StandardShipment("Айгерим", "Алматы", 6m, 100));
        Shipment b = service.Register(new StandardShipment("Ильяс", "Алматы", 5m, 100));
        service.Send(a.Id, "C-01");
        Check.Throws<CourierOverloadedException>(() => service.Send(b.Id, "C-01"));
        Check.Equal(1, received.Count, "событий");
        Check.Equal(a.Id, received[0].Shipment.Id, "посылка");
        Check.Equal("C-01", received[0].Courier?.Id, "курьер");
    }

    // ---------- ЛР11: уведомления ----------

    private static void SmsRejectsLongText()
    {
        var shortNote = new Notification(DateTime.Now, "TRK-0001", "Айгерим", "Тема", "коротко");
        var longNote = shortNote with { Text = new string('х', SmsChannel.MaxLength + 1) };
        INotificationChannel sms = new SmsChannel(TextWriter.Null);
        INotificationChannel email = new EmailChannel(TextWriter.Null);
        Check.True(sms.Accepts(shortNote), "SMS: короткий текст");
        Check.True(!sms.Accepts(longNote), "SMS: длинный текст");
        Check.True(email.Accepts(longNote), "EMAIL: правило по умолчанию");
    }

    private static void NotificationsFlow()
    {
        DeliveryService service = NewService(out _);
        var smsOut = new StringWriter();
        var emailOut = new StringWriter();
        var clock = new FixedClock(new DateTime(2026, 11, 10, 9, 30, 0));
        using var center = new NotificationCenter(service,
            new INotificationChannel[] { new SmsChannel(smsOut), new EmailChannel(emailOut) }, clock);
        Shipment s = service.Register(new ExpressShipment("Сауле", "Алматы", 1.5m, 600));
        service.Send(s.Id, "C-01");
        clock.Advance(TimeSpan.FromHours(2));
        service.Deliver(s.Id);
        string[] sms = Lines(smsOut);
        string[] email = Lines(emailOut);
        Check.Equal(1, sms.Length, "SMS");
        Check.Equal(2, email.Length, "EMAIL");
        Check.Equal($"09:30 SMS → Сауле: {s.Id}: передана курьеру Бекзат, срок доставки 1 дн.",
            sms[0], "текст SMS");
        Check.True(email[1].StartsWith("11:30 EMAIL"), "время второго письма");
    }

    private static void BrokenChannelIsolated()
    {
        DeliveryService service = NewService(out _);
        var emailOut = new StringWriter();
        using var center = new NotificationCenter(service,
            new INotificationChannel[] { new BrokenChannel(), new EmailChannel(emailOut) },
            new FixedClock(new DateTime(2026, 11, 10, 9, 30, 0)));
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        service.Send(s.Id, "C-01");
        Check.Equal(ShipmentStatus.InTransit, s.Status, "статус");
        Check.Equal(1, center.Failed, "сбоев");
        Check.Equal(1, Lines(emailOut).Length, "письмо всё равно ушло");
    }

    private static void DisposeUnsubscribes()
    {
        DeliveryService service = NewService(out _);
        var emailOut = new StringWriter();
        var center = new NotificationCenter(service,
            new INotificationChannel[] { new EmailChannel(emailOut) },
            new FixedClock(new DateTime(2026, 11, 10, 9, 30, 0)));
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        center.Dispose();
        service.Send(s.Id, "C-01");
        Check.Equal(0, Lines(emailOut).Length, "после Dispose писем нет");
    }

    // ---------- ЛР11 шаг 8 ----------

    private static void ReverseComparerWorks()
    {
        var reverse = new ReverseComparer<int>(Comparer<int>.Default);
        Check.True(reverse.Compare(1, 2) > 0, "Compare(1, 2) > 0");
        var list = new List<int> { 3, 1, 2 };
        list.Sort(reverse);
        Check.Equal("3,2,1", string.Join(",", list), "порядок");
    }

    private static void LoadWarningAt80Percent()
    {
        DeliveryService service = NewService(out _);
        var events = new List<CourierLoadEventArgs>();
        service.LoadWarning += (sender, e) => events.Add(e);
        Shipment a = service.Register(new StandardShipment("Айгерим", "Алматы", 7.5m, 100));
        Shipment b = service.Register(new StandardShipment("Ильяс", "Алматы", 0.5m, 100));
        service.Send(a.Id, "C-01");                 // 7,5 из 10 — ниже 80 %
        Check.Equal(0, events.Count, "до порога событий нет");
        service.Send(b.Id, "C-01");                 // 8,0 из 10 — ровно 80 %
        Check.Equal(1, events.Count, "событие на пороге");
        Check.Equal(8m, events[0].LoadKg, "загрузка в событии");
    }

    private static void HistoryDispatchAndDeliver()
    {
        DeliveryService service = NewService(out _);
        using var history = new ShipmentHistory(service);
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        service.Send(s.Id, "C-01");
        service.Deliver(s.Id);
        IReadOnlyList<string> lines = history.Of(s.Id);
        Check.Equal(2, lines.Count, "записей");
        Check.Equal("доставлена", lines[^1], "последняя запись");
    }

    private static void HistorySurvivesCancel()
    {
        DeliveryService service = NewService(out InMemoryRepository<Shipment> shipments);
        using var history = new ShipmentHistory(service);
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        service.Cancel(s.Id);
        Check.True(shipments.FindOrNull(s.Id) == null, "посылки нет в репозитории");
        Check.Equal("отменена", history.Of(s.Id)[^1], "запись об отмене есть");
    }

    // ---------- ЛР12: обобщённые методы и Range<T> ----------

    private static void PagesOfSeven()
    {
        List<int> numbers = Enumerable.Range(1, 7).ToList();
        Check.Equal(3, numbers.PageCount(3), "страниц");
        Check.Equal("4,5,6", string.Join(",", numbers.Page(2, 3)), "вторая страница");
        Check.Equal("7", string.Join(",", numbers.Page(3, 3)), "последняя страница");
        Check.Equal(0, numbers.Page(4, 3).Count(), "за последней страницей пусто");
        Check.Throws<ArgumentOutOfRangeException>(() => numbers.Page(0, 3));
    }

    private static void RangeBounds()
    {
        Range<decimal> kg = Range<decimal>.Parse("2..5", Parsers.Decimal);
        Check.True(kg.Contains(2m) && kg.Contains(5m), "границы включены");
        Check.True(!kg.Contains(5.1m), "5,1 вне диапазона");
        Check.Throws<FormatException>(() => Range<int>.Parse("5..2", Parsers.Int));
        Check.Throws<FormatException>(() => Range<int>.Parse("5", Parsers.Int));
    }

    private static void CountByKeyWorks()
    {
        Dictionary<string, int> counts = new[] { "a", "b", "a" }.CountByKey(x => x);
        Check.Equal(2, counts.Count, "ключей");
        Check.Equal(2, counts["a"], "a");
        Check.Equal(1, counts["b"], "b");
        Check.Equal(0, new List<string>().CountByKey(x => x).Count, "пустой список");
    }

    // ---------- ЛР12: отчёты ----------

    private static void ReportByCity()
    {
        var a = new StandardShipment("Айгерим", "Алматы", 2m, 100);
        var b = new StandardShipment("Ильяс", "Алматы", 3m, 100);
        var c = new StandardShipment("Данияр", "Шымкент", 1m, 100);
        List<CityStats> rows = ShipmentReports.ByCity(new Shipment[] { c, a, b });
        Check.Equal(2, rows.Count, "городов");
        Check.Equal("Алматы", rows[0].City, "первый — с большей выручкой");
        Check.Equal(2, rows[0].Count, "посылок в Алматы");
        Check.Equal(5m, rows[0].TotalKg, "вес в Алматы");
        Check.Equal(a.CalculateCost() + b.CalculateCost(), rows[0].TotalCost, "выручка");
        Check.Equal(0, ShipmentReports.ByCity(new List<Shipment>()).Count, "пустой список");
    }

    private static void ReportWorkload()
    {
        DeliveryService service = NewService(out _);
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 3m, 100));
        service.Register(new StandardShipment("Ильяс", "Алматы", 4m, 100));   // не отправлена
        service.Send(s.Id, "C-01");
        var couriers = new List<Courier>
        {
            new Courier("C-01", "Бекзат", "Алматы", 10),
            new Courier("C-04", "Ержан", "Алматы", 12),
        };
        List<CourierWork> rows = ShipmentReports.Workload(couriers, service.Shipments);
        Check.Equal(2, rows.Count, "оба курьера в отчёте");
        Check.Equal("C-01", rows[0].Courier.Id, "первый — самый загруженный");
        Check.Equal(1, rows[0].Parcels, "посылок у C-01");
        Check.Equal(3m, rows[0].LoadKg, "вес у C-01: неотправленная не считается");
        Check.Equal(0, rows[1].Parcels, "у C-04 пусто, но он в отчёте");
    }

    // ---------- ЛР12, шаг 6: фильтр и топ получателей ----------

    private static void FilterCityAndWeight()
    {
        var a = new StandardShipment("Айгерим", "Алматы", 2m, 100);
        var b = new StandardShipment("Ильяс", "Алматы", 6m, 100);
        var c = new StandardShipment("Данияр", "Шымкент", 3m, 100);
        var all = new Shipment[] { a, b, c };
        var criteria = new Dictionary<string, string> { ["City"] = "алматы", ["kg"] = "1..3" };
        List<Shipment> found = ShipmentReports.Filter(all, criteria).ToList();
        Check.Equal(1, found.Count, "подходит ровно одна");
        Check.Equal(a.Id, found[0].Id, "именно первая посылка");
        Check.Equal(3, ShipmentReports.Filter(all, new Dictionary<string, string>()).Count(),
            "без условий — все три");
    }

    private static void FilterUnknownCriterion()
    {
        var all = new Shipment[] { new StandardShipment("Айгерим", "Алматы", 2m, 100) };
        var ex = Check.Throws<DeliveryException>(
            () => ShipmentReports.Filter(all, new Dictionary<string, string> { ["price"] = "100" }));
        Check.True(ex.Message.Contains("price") && ex.Message.Contains("city"),
            "в сообщении условие и список допустимых");
        Check.Throws<DeliveryException>(
            () => ShipmentReports.Filter(all, new Dictionary<string, string> { ["status"] = "Lost" }));
    }

    private static void TopRecipientsSumAndOrder()
    {
        var a = new StandardShipment("Айгерим", "Алматы", 2m, 100);
        var b = new StandardShipment("Айгерим", "Алматы", 3m, 100);
        var c = new StandardShipment("Ильяс", "Алматы", 1m, 100);
        List<RecipientStats> top = ShipmentReports.TopRecipients(new Shipment[] { c, a, b }, 3);
        Check.Equal("Айгерим", top[0].Recipient, "первый — с большей суммой");
        Check.Equal(2, top[0].Parcels, "посылок у Айгерим");
        Check.Equal(a.CalculateCost() + b.CalculateCost(), top[0].TotalCost, "сумма двух посылок");
        Check.Equal(1, ShipmentReports.TopRecipients(new Shipment[] { c, a, b }, 1).Count, "n = 1");
    }

    // ---------- ЛР12, бонус ----------

    private static void ChunkByMatchesChunk()
    {
        List<int> numbers = Enumerable.Range(1, 7).ToList();
        string mine = string.Join("|", numbers.ChunkBy(3).Select(ch => string.Join(",", ch)));
        string builtIn = string.Join("|", numbers.Chunk(3).Select(ch => string.Join(",", ch)));
        Check.Equal(builtIn, mine, "то же, что Enumerable.Chunk");
        Check.Equal("1,2,3|4,5,6|7", mine, "последний кусок короче");
        Check.Equal(0, new List<int>().ChunkBy(3).Count(), "пустой список");
        // исключение возникает сразу при вызове, без перебора результата
        Check.Throws<ArgumentOutOfRangeException>(() => numbers.ChunkBy(0));
    }

    // ---------- ЛР13: исключения и файлы ----------

    private static void ErrorHierarchy()
    {
        DeliveryException found = new NotFoundException("файл", "a.csv");
        Check.True(found.Message.Contains("a.csv"), "в сообщении есть имя");
        var bad = new DataFormatException("data/in.csv", 7, "плохая строка");
        Check.Equal(7, bad.LineNumber, "номер строки");
        Check.Equal("data/in.csv", bad.FileName, "имя файла");
        Check.True(bad.Message.Contains("in.csv") && bad.Message.Contains("7"), "файл и строка в тексте");
        Check.True(new ValidationException("x") is DeliveryException, "ValidationException — DeliveryException");
    }

    private static void ErrorLogWrites()
    {
        string path = Path.Combine(Path.GetTempPath(), $"lab13-{Guid.NewGuid():N}", "errors.log");
        try
        {
            var log = new ErrorLog(path);
            log.Write(new InvalidOperationException("внешняя", new IOException("внутренняя")));
            string text = File.ReadAllText(path);
            Check.True(text.Contains("InvalidOperationException: внешняя"), "тип и сообщение");
            Check.True(text.Contains("причина: IOException: внутренняя"), "причина из InnerException");
            Check.Equal(1, log.LastEntries(5).Count, "одна запись в журнале");
        }
        finally
        {
            string? dir = Path.GetDirectoryName(path);
            if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    private static void ImportCollectsErrors()
    {
        string csv = string.Join('\n',
            "recipient;city;kg;value",
            "# комментарий",
            "Айгерим;Алматы;2.5;100",
            "Ильяс;Астана;abc;100",
            "Данияр;Шымкент;1.2",
            ";Алматы;3;100",
            "Мадина;Караганда;-4;100",
            "Ержан;Алматы;7;100");
        ImportResult r = ShipmentCsv.Read(new StringReader(csv), "in.csv");
        Check.Equal(2, r.Imported.Count, "импортировано");
        Check.Equal(4, r.Errors.Count, "ошибок");
        Check.Equal(6, r.Total, "всего строк данных");
        Check.Equal("4,5,6,7", string.Join(",", r.Errors.Select(e => e.LineNumber)), "номера строк с ошибками");
        Check.True(r.Errors[0].InnerException is FormatException, "причина сохранена в InnerException");
    }

    private static void ImportNeedsHeader()
    {
        var ex = Check.Throws<DataFormatException>(
            () => ShipmentCsv.Read(new StringReader("Айгерим;Алматы;2.5;100"), "in.csv"));
        Check.Equal(1, ex.LineNumber, "ошибка в первой строке");
        Check.Throws<DataFormatException>(() => ShipmentCsv.Read(new StringReader(""), "empty.csv"));
    }

    private static void SafeWriteKeepsOld()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"lab13-{Guid.NewGuid():N}");
        string path = Path.Combine(dir, "data.txt");
        try
        {
            SafeFile.WriteAllLines(path, new[] { "старые данные" });
            Check.Throws<InvalidOperationException>(() => SafeFile.WriteAllLines(path, Broken()));
            Check.Equal("старые данные", File.ReadAllLines(path)[0], "старый файл цел");
            Check.True(!File.Exists(path + ".tmp"), "временный файл удалён");
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }

        static IEnumerable<string> Broken()
        {
            yield return "половина новых данных";
            throw new InvalidOperationException("сбой посреди записи");
        }
    }

    // ---------- ЛР13, шаг 6 ----------

    private static void ImportRepeatedLine()
    {
        string csv = string.Join('\n',
            "recipient;city;kg;value",
            "Айгерим;Алматы;2.5;100",
            "Ильяс;Астана;3;100",
            "АЙГЕРИМ;алматы;2.50;100",
            "Айгерим;Алматы;2.5;100");
        ImportResult r = ShipmentCsv.Read(new StringReader(csv), "in.csv");
        Check.Equal(2, r.Imported.Count, "импортированы первые вхождения");
        Check.Equal(2, r.Errors.Count, "два повтора");
        Check.Equal("4,5", string.Join(",", r.Errors.Select(e => e.LineNumber)), "номера повторов");
        Check.True(r.Errors.All(e => e.Message.Contains("повтор строки 2")), "K — номер первой такой строки");
    }

    private static void StrictImportRollsBack()
    {
        DeliveryService service = NewService(out _);
        int before = service.Shipments.Count;
        ImportResult r = ShipmentCsv.Read(new StringReader(
            "recipient;city;kg;value\nАйгерим;Алматы;2;100\nИльяс;Астана;abc;100"), "in.csv");
        var ex = Check.Throws<ValidationException>(() => ShipmentCsv.Apply(service, r, strict: true));
        Check.True(ex.Message.Contains("ошибок 1"), "в сообщении число ошибок");
        Check.Equal(before, service.Shipments.Count, "ничего не добавлено");
        Check.Equal(1, ShipmentCsv.Apply(service, r, strict: false), "обычный импорт берёт хорошие строки");
    }

    private static void StrictImportAddsAll()
    {
        DeliveryService service = NewService(out _);
        int before = service.Shipments.Count;
        ImportResult r = ShipmentCsv.Read(new StringReader(
            "recipient;city;kg;value\nАйгерим;Алматы;2;100\nИльяс;Астана;3;100"), "in.csv");
        Check.Equal(2, ShipmentCsv.Apply(service, r, strict: true), "добавлено");
        Check.Equal(before + 2, service.Shipments.Count, "в репозитории стало больше");
    }

    // ---------- ЛР13, бонус ----------

    private static void JsonRoundTrip()
    {
        var shipments = new Shipment[]
        {
            new StandardShipment("Айгерим", "Алматы", 2.5m, 100),
            new StandardShipment("Ильяс", "Астана", 3m, 200),
        };
        string json = ShipmentJson.Write(shipments);
        Check.True(json.Contains("Айгерим"), "кириллица не экранирована");
        ImportResult r = ShipmentJson.Read(new StringReader(json), "out.json");
        Check.Equal(2, r.Imported.Count, "прочитано");
        Check.Equal("Айгерим|Ильяс", string.Join("|", r.Imported.Select(x => x.Recipient)), "получатели");
        Check.Equal(2.5m, r.Imported[0].WeightKg, "вес");
        Check.Throws<DataFormatException>(() => ShipmentJson.Read(new StringReader("[{"), "bad.json"));
    }

    // ---------- ЛР14: карта проекта ----------

    private static string Map() =>
        ProjectMap.ToMermaid(ProjectMap.ProjectTypes(typeof(Program).Assembly, ProjectMap.ServiceTypes));

    private static void MapInheritance()
    {
        string map = Map();
        Check.True(map.Contains("Shipment <|-- ExpressShipment"), "виды посылок");
        Check.True(map.Contains("DeliveryException <|-- ValidationException"), "исключения ЛР13");
        Check.True(map.Contains("Exception <|-- DeliveryException"), "корень иерархии исключений");
        Check.True(!map.Contains("SelfTests"), "служебные типы пропущены");
    }

    private static void MapInterfaces()
    {
        string map = Map();
        Check.True(map.Contains("IRepository~T~ <|.. InMemoryRepository~T~"), "интерфейс (TODO А)");
        Check.True(map.Contains("DeliveryService --> \"*\" Shipment : Shipments"), "коллекция посылок");
        Check.True(map.Contains("IEntity <|.. Shipment") && !map.Contains("IEntity <|.. ExpressShipment"),
            "интерфейс у самого типа, а не у наследников");
    }

    private static void MapWarnings()
    {
        List<string> w = ProjectMap.Warnings(new[] { typeof(BadField), typeof(BadSetter), typeof(GoodInit), typeof(StrayError) });
        Check.Equal(3, w.Count, "замечаний (TODO Б)");
        Check.True(w[0].Contains("BadField.Weight"), "публичное поле");
        Check.True(w[1].Contains("BadSetter.Weight"), "публичный set");
        Check.True(w[2].Contains("StrayError"), "исключение мимо DeliveryException (TODO Б)");
    }

    // образцы для проверки замечаний — вложенные классы SelfTests
    private class BadField { public decimal Weight = 1; }
    private class BadSetter { public decimal Weight { get; set; } }
    private class GoodInit { public decimal Weight { get; init; } public const int Max = 30; }
    private class StrayError : Exception { }

    // R1: точка проверки, открытая рефакторингом — каждый вид посылки переживает запись и чтение в обоих хранилищах
    private static void StoresKeepAllKinds()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"lab14-{Guid.NewGuid():N}");
        try
        {
            var all = new Shipment[]
            {
                new StandardShipment("Айгерим", "Алматы", 2.5m, 100),
                new ExpressShipment("Ильяс", "Астана", 1m, 200),
                new FragileShipment("Данияр", "Шымкент", 1.5m, 300, 40000m),
                new InternationalShipment("Тимур", "Ташкент", "Узбекистан", 3m, 1900, 50000m),
            };
            foreach (IShipmentStore store in new IShipmentStore[]
                { new CsvShipmentStore(Path.Combine(dir, "a.csv")), new JsonShipmentStore(Path.Combine(dir, "a.json")) })
            {
                store.Save(all);
                LoadResult<Shipment> back = store.Load();
                string name = store.GetType().Name;
                Check.Equal(0, back.Errors.Count, $"{name}: ошибок загрузки");
                Check.Equal(4, back.Items.Count, $"{name}: посылок");
                for (int i = 0; i < all.Length; i++)
                {
                    Check.Equal(all[i].TypeName, back.Items[i].TypeName, $"{name}: вид");
                    Check.Equal(all[i].OptionalDeclaredValue, back.Items[i].OptionalDeclaredValue, $"{name}: ценность");
                    Check.Equal(all[i].OptionalCountry, back.Items[i].OptionalCountry, $"{name}: страна");
                    Check.Equal(all[i].CalculateCost(), back.Items[i].CalculateCost(), $"{name}: стоимость");
                }
            }
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    // R5: журнал в памяти — подмена, возможная благодаря интерфейсу IErrorLog
    private sealed class MemoryLog : IErrorLog
    {
        public List<Exception> Written { get; } = new();
        public string Location => "память";
        public void Write(Exception ex) => Written.Add(ex);
        public List<string> LastEntries(int n) => Written.TakeLast(n).Select(e => e.Message).ToList();
    }

    private static void MenuLogsInternalErrors()
    {
        var log = new MemoryLog();
        var output = new StringWriter();
        var menu = new ConsoleMenu(new StringReader(""), output) { Log = log };
        menu.Add(new MenuCommand("bad", "bad", "ввод", 0, _ => throw new ValidationException("так нельзя")));
        menu.Add(new MenuCommand("num", "num", "число", 0, _ => int.Parse("x")));
        menu.Add(new MenuCommand("boom", "boom", "сбой", 0, _ => throw new InvalidOperationException("сбой программы")));

        menu.Execute("bad");
        menu.Execute("num");
        Check.Equal(0, log.Written.Count, "ошибки ввода в журнал не попадают");
        menu.Execute("boom");
        Check.Equal(1, log.Written.Count, "внутренняя ошибка записана в журнал");
        string text = output.ToString();
        Check.True(text.Contains("ошибка: так нельзя"), "DeliveryException показан как есть");
        Check.True(text.Contains("неверный аргумент"), "FormatException — неверный аргумент");
        Check.True(text.Contains("внутренняя ошибка InvalidOperationException") && text.Contains("память"),
            "внутренняя ошибка: тип и место журнала");
    }

    // Вопрос Е ЛР14: событие вызывается после Dispatch(); подписчик видит уже изменённое состояние,
    // а повторная отправка (ошибка внутри Dispatch) событие не вызывает
    private static void DispatchedOnlyAfterSuccess()
    {
        DeliveryService service = NewService(out _);
        var seen = new List<ShipmentStatus>();
        service.Dispatched += (_, e) => seen.Add(e.Shipment.Status);   // статус — в момент события
        Shipment s = service.Register(new StandardShipment("Айгерим", "Алматы", 2m, 100));
        service.Send(s.Id, "C-01");
        Check.Throws<InvalidOperationException>(() => service.Send(s.Id, "C-04"));
        Check.Equal(1, seen.Count, "при ошибке события нет");
        Check.Equal(ShipmentStatus.InTransit, seen[0], "подписчик видит посылку уже в пути");
    }

    private static string[] Lines(StringWriter w)
        => w.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    // Канал, который всегда «падает»
    private sealed class BrokenChannel : INotificationChannel
    {
        public string Name => "BROKEN";
        public void Send(Notification n) => throw new IOException("нет связи");
    }
}
