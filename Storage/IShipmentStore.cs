// Результат загрузки: что прочитали и какие строки не удалось разобрать
public record LoadResult<T>(List<T> Items, List<string> Errors);

// Хранилище посылок: Program не знает, CSV это, JSON или база данных
public interface IShipmentStore
{
    LoadResult<Shipment> Load();
    void Save(IEnumerable<Shipment> shipments);
}
