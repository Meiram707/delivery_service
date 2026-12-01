// Репозиторий в памяти: список для порядка, словарь для поиска по id
public class InMemoryRepository<T> : IRepository<T> where T : IEntity
{
    private readonly string entityName;
    private readonly List<T> items = new();
    private readonly Dictionary<string, T> byId = new(StringComparer.OrdinalIgnoreCase);

    public InMemoryRepository(string entityName)
    {
        this.entityName = entityName;
    }

    public void Add(T item)
    {
        if (byId.ContainsKey(item.Id))
            throw new DeliveryException($"{entityName} с id {item.Id} уже есть");
        byId[item.Id] = item;
        items.Add(item);
    }

    public T Get(string id) => FindOrNull(id) ?? throw new EntityNotFoundException(entityName, id);

    public T? FindOrNull(string id) => byId.TryGetValue(id, out T? item) ? item : default;

    // ЛР10, TODO Б: удаление из словаря и из списка
    public bool Remove(string id)
    {
        if (!byId.TryGetValue(id, out T? item))
            return false;
        byId.Remove(id);
        items.Remove(item!);
        return true;
    }

    public IReadOnlyList<T> All => items;

    public int Count => items.Count;
}
