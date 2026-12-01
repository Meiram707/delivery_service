// Стандартная доставка (ЛР7). Цена: 800 + 200 за кг + 1,5 за км
public class StandardShipment : Shipment
{
    public const decimal BaseRate = 800;
    public const decimal RatePerKg = 200;
    public const decimal RatePerKm = 1.5m;
    public const int BaseDays = 2;          // R2: срок = 2 дня + 1 день на каждые 400 км
    public const int KmPerDay = 400;

    public StandardShipment(string recipient, string city, decimal weightKg, int distanceKm)
        : base(recipient, city, weightKg, distanceKm)
    {
    }

    public override string TypeName => "Стандарт";
    public override decimal CalculateCost() => LinearCost(BaseRate, RatePerKg, RatePerKm);
    public override int EstimateDays() => BaseDays + DistanceKm / KmPerDay;
}
