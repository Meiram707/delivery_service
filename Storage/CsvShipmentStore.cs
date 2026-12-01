public class CsvShipmentStore : IShipmentStore
{
    private readonly string path;

    public CsvShipmentStore(string path)
    {
        this.path = path;
    }

    public LoadResult<Shipment> Load()
    {
        var items = new List<Shipment>();
        var errors = new List<string>();
        if (!File.Exists(path))
            return new LoadResult<Shipment>(items, errors);   // первый запуск 

        string[] lines = File.ReadAllLines(path);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            try
            {
                items.Add(ShipmentCsv.ParseRecord(line, i + 1));
            }
            catch (InvalidOrderLineException ex)
            {
                errors.Add(ex.Message);
            }
        }
        return new LoadResult<Shipment>(items, errors);
    }

    public void Save(IEnumerable<Shipment> shipments)
    {
        // ЛР13: запись «всё или ничего» вынесена в SafeFile (временный файл + File.Move)
        var lines = new List<string>
        {
            "# номер;статус;курьер;вид;получатель;город;вес;км;ценность;страна"
        };
        lines.AddRange(shipments.Select(ShipmentCsv.ToRecord));
        SafeFile.WriteAllLines(path, lines);
    }
}
