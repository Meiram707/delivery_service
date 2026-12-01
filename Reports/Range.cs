using System.Globalization;

// ЛР12: диапазон «от..до» для любых сравнимых значений: decimal, int, DateTime…
public readonly record struct Range<T>(T From, T To) where T : IComparable<T>
{
    // Границы включены
    public bool Contains(T value) => value.CompareTo(From) >= 0 && value.CompareTo(To) <= 0;

    // Разбор строки вида "2..9.5"; как превратить текст в T — решает вызывающий
    public static Range<T> Parse(string text, Func<string, T> parse)
    {
        string[] parts = text.Split("..");
        if (parts.Length != 2)
            throw new FormatException($"ожидается «от..до», получено «{text}»");
        T from = parse(parts[0]);
        T to = parse(parts[1]);
        if (from.CompareTo(to) > 0)
            throw new FormatException($"начало больше конца: «{text}»");
        return new Range<T>(from, to);
    }

    public override string ToString() => $"{From}..{To}";
}

// Готовые парсеры: точка как разделитель, как в команде add
public static class Parsers
{
    public static decimal Decimal(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);
    public static int Int(string s) => int.Parse(s, CultureInfo.InvariantCulture);
}
