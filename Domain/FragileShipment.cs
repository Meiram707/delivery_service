public sealed class FragileShipment : StandardShipment, IInsurable
{
    public const decimal PackagingFee = 1000;
    public const decimal CostFactor = 1.5m;          // R2: наценка за хрупкость
    public const decimal InsuranceRate = 0.03m;      // R2: страховка = 3 % ценности, но не меньше минимума
    public const decimal MinInsurance = 1000;
    public decimal DeclaredValue { get; }

    public FragileShipment(string recipient, string city, decimal weightKg, int distanceKm,
                           decimal declaredValue)
        : base(recipient, city, weightKg, distanceKm)
    {
        if (declaredValue <= 0)
            throw new ArgumentOutOfRangeException(nameof(declaredValue),
                "объявленная ценность должна быть больше 0");
        DeclaredValue = declaredValue;
    }

    public override string TypeName => "Хрупкая";
    public override decimal CalculateCost() => base.CalculateCost() * CostFactor + PackagingFee;
    public override int EstimateDays() => base.EstimateDays() + 1;
    public override string GetNote() => " | осторожно, стекло";
    public override decimal? OptionalDeclaredValue => DeclaredValue;       // R1
    public decimal CalculateInsurance() => Math.Max(DeclaredValue * InsuranceRate, MinInsurance);
}
