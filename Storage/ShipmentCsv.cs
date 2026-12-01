using System.Globalization;

// ЛР13: результат импорта — что загрузили и что пропустили
public record ImportResult(List<Shipment> Imported, List<DataFormatException> Errors)
{
    public int Total => Imported.Count + Errors.Count;
}

// Формат CSV для посылок. ЛР9: строка заказа. ЛР10: запись хранилища с номером, статусом и курьером
public static class ShipmentCsv
{
    public const char Separator = ';';
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

  
    public static Shipment FromFields(string[] f)
    {
        int expected = f[0] switch { "Хрупкая" => 6, "Междунар." => 7, _ => 5 };
        if (f.Length < expected)
            throw new DeliveryException($"ожидалось {expected} полей, получено {f.Length}");
        string recipient = f[1].Trim();
        string city = f[2].Trim();
        decimal weight = decimal.Parse(f[3], Inv);
        int distance = int.Parse(f[4], Inv);
        return f[0] switch
        {
            "Стандарт"  => new StandardShipment(recipient, city, weight, distance),
            "Экспресс"  => new ExpressShipment(recipient, city, weight, distance),
            "Хрупкая"   => new FragileShipment(recipient, city, weight, distance,
                                               decimal.Parse(f[5], Inv)),
            "Междунар." => new InternationalShipment(recipient, city, f[6].Trim(),
                                               weight, distance, decimal.Parse(f[5], Inv)),
            _ => throw new DeliveryException($"неизвестный вид доставки «{f[0]}»")
        };
    }

    public static Shipment Parse(string line, int lineNumber)
    {
        try
        {
            return FromFields(line.Split(Separator));
        }
        catch (Exception ex) when (ex is DeliveryException or FormatException or ArgumentException)
        {
            throw new InvalidOrderLineException(lineNumber, ex.Message, ex);
        }
    }

  
    public static string ToLine(Shipment s)
    {
        string line = string.Join(Separator, s.TypeName, s.Recipient, s.City,
                                  s.WeightKg.ToString(Inv), s.DistanceKm.ToString(Inv));
        // R1: вид посылки сам говорит, есть ли у него ценность и страна; порядок полей прежний
        if (s.OptionalDeclaredValue is decimal value)
            line += Separator + value.ToString(Inv);
        if (s.OptionalCountry is string country)
            line += Separator + country;
        return line;
    }

  
    public static string ToRecord(Shipment s)
        => string.Join(Separator, s.TrackingNumber, s.Status, s.CourierId ?? "-", ToLine(s));

    public static Shipment ParseRecord(string line, int lineNumber)
    {
        string[] f = line.Split(Separator, 4);       // не больше 4 частей: хвост — это ToLine
        if (f.Length < 4)
            throw new InvalidOrderLineException(lineNumber, "запись короче 4 полей");
        if (!Enum.TryParse(f[1], out ShipmentStatus status))
            throw new InvalidOrderLineException(lineNumber, $"неизвестный статус «{f[1]}»");
        Shipment s = Parse(f[3], lineNumber);
        try
        {
            s.Restore(f[0], status, f[2] == "-" ? null : f[2]);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOrderLineException(lineNumber, ex.Message, ex);
        }
        return s;
    }

    // ---------- ЛР13: импорт файла склада ----------

    public const string Header = "recipient;city;kg;value";

    // Читает из любого TextReader: файл (StreamReader) или строка в тесте (StringReader)
    public static ImportResult Read(TextReader reader, string fileName)
    {
        ArgumentNullException.ThrowIfNull(reader);
        string? header = reader.ReadLine();
        if (header?.Trim() != Header)
            throw new DataFormatException(fileName, 1, $"ожидается заголовок «{Header}»");

        var result = new ImportResult(new List<Shipment>(), new List<DataFormatException>());
        var firstSeen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);   // шаг 6.2
        int lineNumber = 1;
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;                                  // пустые строки и комментарии
            Shipment shipment;
            try
            {
                shipment = ParseLine(line);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException)
            {                                              // плохая строка: запоминаем и идём дальше
                result.Errors.Add(new DataFormatException(fileName, lineNumber, ex.Message, ex));
                continue;
            }
            string key = $"{shipment.Recipient}|{shipment.City}|{shipment.WeightKg.ToString("0.############################", Inv)}";
            if (firstSeen.TryGetValue(key, out int first))
            {
                result.Errors.Add(new DataFormatException(fileName, lineNumber, $"повтор строки {first}"));
                continue;
            }
            firstSeen[key] = lineNumber;
            result.Imported.Add(shipment);
        }
        return result;
    }

    // ЛР13, шаг 6.1: регистрирует посылки; в строгом режиме при любой ошибке — не регистрирует ничего
    public static int Apply(DeliveryService service, ImportResult result, bool strict)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(result);
        if (strict && result.Errors.Count > 0)
            throw new ValidationException($"строгий импорт отменён: ошибок {result.Errors.Count}");
        foreach (Shipment s in result.Imported)
            service.Register(s);
        return result.Imported.Count;
    }

    // Одна строка → посылка. Любая ошибка данных — FormatException с понятным текстом
    private static Shipment ParseLine(string line)
    {
        string[] f = line.Split(';');
        // TODO Б (выполнено): ровно 4 поля; непустые получатель и город
        if (f.Length != 4)
            throw new FormatException($"ожидается 4 поля, получено {f.Length}");
        if (string.IsNullOrWhiteSpace(f[0]))
            throw new FormatException("пустой получатель");
        if (string.IsNullOrWhiteSpace(f[1]))
            throw new FormatException("пустой город");
        decimal kg = Field(f[2], "kg", Parsers.Decimal);
        if (kg <= 0)
            throw new FormatException($"вес должен быть больше 0, получено {kg}");
        int value = Field(f[3], "value", Parsers.Int);     // value — расстояние в км (distanceKm)
        return new StandardShipment(f[0].Trim(), f[1].Trim(), kg, value);
    }

    // Разбор поля: системное сообщение заменяем своим, исходное — в InnerException
    private static T Field<T>(string text, string name, Func<string, T> parse)
    {
        try
        {
            return parse(text.Trim());
        }
        catch (FormatException ex)
        {
            throw new FormatException($"поле {name}: «{text}» — не число", ex);
        }
        catch (OverflowException ex)
        {
            throw new FormatException($"поле {name}: «{text}» — слишком большое число", ex);
        }
    }
}
