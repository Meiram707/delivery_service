// Ключи сортировки: «ключ → компаратор». Регистр не важен
public static class ShipmentSorting
{
    private static readonly Dictionary<string, IComparer<Shipment>> keys =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["cost"] = Comparer<Shipment>.Default,
            ["days"] = Comparer<Shipment>.Create((a, b) => a.EstimateDays().CompareTo(b.EstimateDays())),
            ["weight"] = Comparer<Shipment>.Create((a, b) => a.WeightKg.CompareTo(b.WeightKg)),
        };

    public static IComparer<Shipment> Get(string key)
    {
        if (keys.TryGetValue(key, out IComparer<Shipment>? comparer))
            return comparer;
        throw new ValidationException(
            $"неизвестный ключ «{key}», есть: {string.Join(", ", keys.Keys)}");
    }
}

// Декоратор: меняет порядок любого компаратора на обратный
public sealed class ReverseComparer<T> : IComparer<T>
{
    private readonly IComparer<T> inner;

    public ReverseComparer(IComparer<T> inner)
    {
        this.inner = inner;
    }

    public int Compare(T? x, T? y) => inner.Compare(y, x);
}
