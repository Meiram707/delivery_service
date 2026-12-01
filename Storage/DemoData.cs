// Демонстрационные данные: справочник курьеров и пять посылок для первого запуска
public static class DemoData
{
    public static IEnumerable<Courier> Couriers() => new[]
    {
        new Courier("C-01", "Бекзат", "Алматы", 10),
        new Courier("C-02", "Айдана", "Шымкент", 8),
        new Courier("C-03", "Марат", "Караганда", 15),
        new Courier("C-04", "Ержан", "Алматы", 12),   // ЛР11
        new Courier("C-05", "Динара", "Павлодар", 7), // ЛР11
    };

    public static IEnumerable<Shipment> Shipments() => new Shipment[]
    {
        new StandardShipment("Айгерим", "Алматы", 2.5m, 1200),
        new StandardShipment("Данияр", "Алматы", 4.0m, 300),
        new FragileShipment("Жанна", "Шымкент", 1.5m, 500, 40000),
        new ExpressShipment("Ерлан", "Павлодар", 6.0m, 440),
        new InternationalShipment("Тимур", "Ташкент", "Узбекистан", 3.0m, 1900, 50000),
    };
}
