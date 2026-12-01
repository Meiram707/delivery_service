// Экспресс-доставка (ЛР7). Цена: 2000 + 400 за кг + 3 за км
public class ExpressShipment : Shipment
{
    public const decimal BaseRate = 2000;
    public const decimal RatePerKg = 400;
    public const decimal RatePerKm = 3;
    public const int BaseDays = 1;          // R2: срок = 1 день + 1 день на каждые 1000 км
    public const int KmPerDay = 1000;

    public ExpressShipment(string recipient, string city, decimal weightKg, int distanceKm)
        : base(recipient, city, weightKg, distanceKm)
    {
    }

    public override string TypeName => "Экспресс";
    public override decimal CalculateCost() => LinearCost(BaseRate, RatePerKg, RatePerKm);
    public override int EstimateDays() => BaseDays + DistanceKm / KmPerDay;
}
