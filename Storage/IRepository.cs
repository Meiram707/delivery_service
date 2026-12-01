// Всё, что хранится в репозитории, обязано иметь уникальный id
public interface IRepository<T> where T : IEntity
{
    void Add(T item);
    T Get(string id);
    T? FindOrNull(string id);
    bool Remove(string id);
    IReadOnlyList<T> All { get; }
    int Count { get; }
}
