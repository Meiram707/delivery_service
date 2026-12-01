// ЛР12: строки отчётов — неизменяемые записи с вычисляемыми свойствами
public record CityStats(string City, int Count, decimal TotalKg, decimal TotalCost)
{
    public decimal AvgKg => Count == 0 ? 0 : TotalKg / Count;
}

public record CourierWork(Courier Courier, int Parcels, decimal LoadKg)
{
    public decimal Share => LoadKg / Courier.MaxLoadKg;
}

// ЛР12, шаг 6: строка отчёта «топ получателей»
public record RecipientStats(string Recipient, int Parcels, decimal TotalCost);

// Отчёты только читают коллекции: состояния нет, Domain и DeliveryService не меняются
public static class ShipmentReports
{
    // Сводка по городам: дороже — выше, при равной выручке — по алфавиту
    public static List<CityStats> ByCity(IEnumerable<Shipment> shipments)
        => shipments
            .GroupBy(s => s.City)
            .Select(g => new CityStats(
                g.Key,
                g.Count(),
                g.Sum(s => s.WeightKg),
                g.Sum(s => s.CalculateCost())))
            .OrderByDescending(c => c.TotalCost)
            .ThenBy(c => c.City)
            .ToList();

    // TODO Б (выполнено): все статусы, даже те, у которых 0 посылок
    public static Dictionary<ShipmentStatus, int> ByStatus(IEnumerable<Shipment> shipments)
    {
        Dictionary<ShipmentStatus, int> counts = shipments.CountByKey(s => s.Status);
        return Enum.GetValues<ShipmentStatus>()
            .ToDictionary(status => status, status => counts.GetValueOrDefault(status));
    }

    // Загрузка курьеров: левое соединение — курьер без посылок тоже в отчёте
    public static List<CourierWork> Workload(IEnumerable<Courier> couriers, IEnumerable<Shipment> shipments)
        => couriers
            .GroupJoin(
                shipments.Where(s => s.Status == ShipmentStatus.InTransit),
                c => c.Id,
                s => s.CourierId ?? "",
                (c, parcels) => new CourierWork(c, parcels.Count(), parcels.Sum(p => p.WeightKg)))
            .OrderByDescending(w => w.Share)
            .ThenBy(w => w.Courier.Id)
            .ToList();

    // ЛР12, шаг 6.1: поиск по необязательным условиям, объединённым через «И».
    // Метод не итератор: ошибки в условиях выбрасываются сразу при вызове,
    // а сами Where выполнятся позже — при переборе результата.
    public static IEnumerable<Shipment> Filter(
        IEnumerable<Shipment> shipments, IReadOnlyDictionary<string, string> criteria)
    {
        ArgumentNullException.ThrowIfNull(shipments);
        ArgumentNullException.ThrowIfNull(criteria);

        IEnumerable<Shipment> query = shipments;
        foreach (KeyValuePair<string, string> pair in criteria)
        {
            string key = pair.Key.ToLowerInvariant();
            string value = pair.Value;
            switch (key)
            {
                case "city":
                    query = query.Where(s => s.City.Equals(value, StringComparison.OrdinalIgnoreCase));
                    break;

                case "status":
                    if (!Enum.TryParse(value, ignoreCase: true, out ShipmentStatus status)
                        || !Enum.IsDefined(status))
                        throw new ValidationException(
                            $"неизвестный статус «{value}», есть: {string.Join(", ", Enum.GetNames<ShipmentStatus>())}");
                    query = query.Where(s => s.Status == status);
                    break;

                case "kg":
                    Range<decimal> kg = ParseRange(key, value, Parsers.Decimal);
                    query = query.Where(s => kg.Contains(s.WeightKg));
                    break;

                case "days":
                    Range<int> days = ParseRange(key, value, Parsers.Int);
                    query = query.Where(s => days.Contains(s.EstimateDays()));
                    break;

                default:
                    throw new ValidationException(
                        $"неизвестное условие «{pair.Key}», есть: city, status, kg, days");
            }
        }
        return query;
    }

    // Ошибки формата числа превращаем в понятное сообщение предметной области
    private static Range<T> ParseRange<T>(string key, string value, Func<string, T> parser)
        where T : IComparable<T>
    {
        try
        {
            return Range<T>.Parse(value, parser);
        }
        catch (FormatException ex)
        {
            throw new ValidationException($"условие {key}: {ex.Message}", ex);
        }
    }

    // ЛР12, шаг 6.3: n получателей с наибольшей суммой CalculateCost(); при равенстве — по имени
    public static List<RecipientStats> TopRecipients(IEnumerable<Shipment> shipments, int n)
    {
        ArgumentNullException.ThrowIfNull(shipments);
        if (n < 1)
            throw new ArgumentOutOfRangeException(nameof(n), "n должно быть не меньше 1");
        return shipments
            .GroupBy(s => s.Recipient, StringComparer.OrdinalIgnoreCase)
            .Select(g => new RecipientStats(g.Key, g.Count(), g.Sum(s => s.CalculateCost())))
            .OrderByDescending(r => r.TotalCost)
            .ThenBy(r => r.Recipient)
            .Take(n)
            .ToList();
    }
}
