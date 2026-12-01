public class InternationalShipment : Shipment, IInsurable
{
    public const decimal BaseRate = 5000;            // R2: тариф: 5000 + 1500 за кг + 4 за км + таможня
    public const decimal RatePerKg = 1500;
    public const decimal RatePerKm = 4;
    public const decimal CustomsFee = 3000;
    public const int BaseDays = 7;                   // R2: срок = 7 дней + 1 день на каждые 1000 км
    public const int KmPerDay = 1000;
    public const decimal InsuranceRate = 0.02m;      // R2: страховка = 2 % ценности, но не меньше минимума
    public const decimal MinInsurance = 1500;
    public string Country { get; }
    public decimal DeclaredValue { get; }

    public InternationalShipment(string recipient, string city, string country,
                                 decimal weightKg, int distanceKm, decimal declaredValue)
        : base(recipient, city, weightKg, distanceKm)
    {
        if (string.IsNullOrWhiteSpace(country))
            throw new ArgumentException("не указана страна", nameof(country));
        if (declaredValue <= 0)
            throw new ArgumentOutOfRangeException(nameof(declaredValue),
                "объявленная ценность должна быть больше 0");
        Country = country;
        DeclaredValue = declaredValue;
    }

    public override string TypeName => "Междунар.";
    public override decimal CalculateCost() => LinearCost(BaseRate, RatePerKg, RatePerKm) + CustomsFee;
    public override int EstimateDays() => BaseDays + DistanceKm / KmPerDay;
    public override string GetNote() => $" | {Country}, таможня";
    public override decimal? OptionalDeclaredValue => DeclaredValue;       // R1
    public override string? OptionalCountry => Country;                    // R1
    public decimal CalculateInsurance() => Math.Max(DeclaredValue * InsuranceRate, MinInsurance);
}
