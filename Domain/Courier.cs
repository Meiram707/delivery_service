// Курьер: работает в одном городе и может везти ограниченный вес
public class Courier : IEntity
{
    public string Id { get; }
    public string Name { get; }
    public string City { get; }
    public decimal MaxLoadKg { get; }

    public Courier(string id, string name, string city, decimal maxLoadKg)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("не указан код курьера", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("не указано имя курьера", nameof(name));
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("не указан город", nameof(city));
        if (maxLoadKg <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxLoadKg),
                "грузоподъёмность должна быть больше 0");
        Id = id;
        Name = name;
        City = city;
        MaxLoadKg = maxLoadKg;
    }

    public override string ToString() => $"{Id} | {Name,-7} | {City,-9} | до {MaxLoadKg,2:0} кг";
}
