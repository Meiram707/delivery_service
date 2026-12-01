// ЛР12: обобщённые методы-расширения, подходят для любых T
public static class CollectionExtensions
{
    // Страница списка: номера страниц с 1
    public static IEnumerable<T> Page<T>(this IEnumerable<T> source, int page, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (page < 1)
            throw new ArgumentOutOfRangeException(nameof(page), "номер страницы начинается с 1");
        if (size < 1)
            throw new ArgumentOutOfRangeException(nameof(size), "размер страницы от 1");
        return source.Skip((page - 1) * size).Take(size);
    }

    // Сколько страниц нужно для коллекции: округление вверх
    public static int PageCount<T>(this IReadOnlyCollection<T> source, int size)
        => (source.Count + size - 1) / size;

    // Сколько элементов с каждым значением ключа
    public static Dictionary<TKey, int> CountByKey<T, TKey>(
        this IEnumerable<T> source, Func<T, TKey> keySelector)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(keySelector);
        var result = new Dictionary<TKey, int>();
        foreach (T item in source)
        {
            TKey key = keySelector(item);
            result[key] = result.GetValueOrDefault(key) + 1;   // нет ключа — GetValueOrDefault даёт 0
        }
        return result;
    }

    // ★ Бонус: куски по size элементов, последний может быть короче.
    // Внешний метод проверяет аргументы сразу при вызове,
    // а локальная функция-итератор (yield return) работает лениво при переборе.
    public static IEnumerable<List<T>> ChunkBy<T>(this IEnumerable<T> source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (size < 1)
            throw new ArgumentOutOfRangeException(nameof(size), "размер куска от 1");
        return Iterate(source, size);

        static IEnumerable<List<T>> Iterate(IEnumerable<T> items, int chunkSize)
        {
            var chunk = new List<T>(chunkSize);
            foreach (T item in items)
            {
                chunk.Add(item);
                if (chunk.Count == chunkSize)
                {
                    yield return chunk;
                    chunk = new List<T>(chunkSize);
                }
            }
            if (chunk.Count > 0)
                yield return chunk;
        }
    }
}
