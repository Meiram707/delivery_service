using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

// ★ ЛР13, бонус: JSON-вариант обмена посылками.
// Имя ShipmentDto уже занято DTO хранилища из ЛР10 (JsonShipmentStore), поэтому здесь — ShipmentImportDto
public record ShipmentImportDto(string Recipient, string City, decimal WeightKg, int Value);

public static class ShipmentJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)     // кириллица остаётся читаемой
    };

    public static string Write(IEnumerable<Shipment> shipments)
    {
        ArgumentNullException.ThrowIfNull(shipments);
        var dtos = shipments
            .Select(s => new ShipmentImportDto(s.Recipient, s.City, s.WeightKg, s.DistanceKm))
            .ToList();
        return JsonSerializer.Serialize(dtos, Options);
    }

    // Ошибка синтаксиса JSON ломает весь документ: пропустить одну запись нельзя, поэтому — исключение.
    // Ошибка в данных одной записи (вес -4) — собирается в список, как строка CSV.
    public static ImportResult Read(TextReader reader, string fileName)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<ShipmentImportDto?>? dtos;
        try
        {
            dtos = JsonSerializer.Deserialize<List<ShipmentImportDto?>>(reader.ReadToEnd(), Options);
        }
        catch (JsonException ex)
        {
            int line = (int)((ex.LineNumber ?? 0) + 1);            // LineNumber считается с 0
            throw new DataFormatException(fileName, line, $"некорректный JSON: {ex.Message}", ex);
        }

        var result = new ImportResult(new List<Shipment>(), new List<DataFormatException>());
        int number = 0;
        foreach (ShipmentImportDto? dto in dtos ?? new List<ShipmentImportDto?>())
        {
            number++;                                              // номер записи в массиве
            try
            {
                if (dto is null)
                    throw new FormatException("пустая запись");
                result.Imported.Add(new StandardShipment(dto.Recipient, dto.City, dto.WeightKg, dto.Value));
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException)
            {
                result.Errors.Add(new DataFormatException(fileName, number, $"запись {number}: {ex.Message}", ex));
            }
        }
        return result;
    }
}
