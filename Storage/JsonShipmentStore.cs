using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
public record ShipmentDto(string TrackingNumber, string Status, string? CourierId,
                          string Type, string Recipient, string City,
                          decimal WeightKg, int DistanceKm,
                          decimal? DeclaredValue, string? Country);


public class JsonShipmentStore : IShipmentStore
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping    // кириллица без \uXXXX
    };

    private readonly string path;

    public JsonShipmentStore(string path)
    {
        this.path = path;
    }

    public LoadResult<Shipment> Load()
    {
        var items = new List<Shipment>();
        var errors = new List<string>();
        if (!File.Exists(path))
            return new LoadResult<Shipment>(items, errors);

        List<ShipmentDto>? dtos;
        try
        {
            dtos = JsonSerializer.Deserialize<List<ShipmentDto>>(File.ReadAllText(path), Options);
        }
        catch (JsonException ex)
        {
            errors.Add($"файл {path} испорчен: {ex.Message}");
            return new LoadResult<Shipment>(items, errors);
        }

        int number = 0;
        foreach (ShipmentDto dto in dtos ?? new List<ShipmentDto>())
        {
            number++;
            try
            {
                items.Add(FromDto(dto));
            }
            catch (Exception ex) when (ex is DeliveryException or FormatException or ArgumentException)
            {
                errors.Add($"запись {number}: {ex.Message}");
            }
        }
        return new LoadResult<Shipment>(items, errors);
    }

    public void Save(IEnumerable<Shipment> shipments)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(shipments.Select(ToDto).ToList(), Options));
        File.Move(tmp, path, overwrite: true);
    }

    private static ShipmentDto ToDto(Shipment s) => new ShipmentDto(
        s.TrackingNumber, s.Status.ToString(), s.CourierId, s.TypeName, s.Recipient, s.City,
        s.WeightKg, s.DistanceKm,
        s.OptionalDeclaredValue,      // R1: без switch по типу
        s.OptionalCountry);

    // Новая посылка создаётся тем же FromFields, что и для CSV; состояние возвращает Restore
    private static Shipment FromDto(ShipmentDto d)
    {
        if (!Enum.TryParse(d.Status, out ShipmentStatus status))
            throw new DeliveryException($"неизвестный статус «{d.Status}»");
        string[] fields =
        {
            d.Type, d.Recipient, d.City, d.WeightKg.ToString(Inv), d.DistanceKm.ToString(Inv),
            d.DeclaredValue?.ToString(Inv) ?? "", d.Country ?? ""
        };
        Shipment s = ShipmentCsv.FromFields(fields);
        s.Restore(d.TrackingNumber, status, d.CourierId);
        return s;
    }
}
