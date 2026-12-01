// Базовое исключение предметной области (ЛР9)
public class DeliveryException : Exception
{
    public DeliveryException(string message) : base(message) { }
    public DeliveryException(string message, Exception? inner) : base(message, inner) { }
}

// ЛР10: заменяет ShipmentNotFoundException — подходит для любой сущности репозитория
public class EntityNotFoundException : DeliveryException
{
    public string EntityName { get; }
    public string Id { get; }

    public EntityNotFoundException(string entityName, string id)
        : base($"не найдено: {entityName} {id}")
    {
        EntityName = entityName;
        Id = id;
    }
}

// Ошибка в строке файла (ЛР9)
public class InvalidOrderLineException : DeliveryException
{
    public int LineNumber { get; }

    public InvalidOrderLineException(int lineNumber, string message, Exception? inner = null)
        : base($"строка {lineNumber}: {message}", inner)
    {
        LineNumber = lineNumber;
    }
}

// ЛР10: посылка не помещается в лимит курьера
public class CourierOverloadedException : DeliveryException
{
    public string CourierId { get; }
    public decimal FreeKg { get; }

    public CourierOverloadedException(Courier courier, decimal currentLoadKg, decimal weightKg)
        : base($"курьер {courier.Id} перегружен: " +
               $"везёт {currentLoadKg:0.0} из {courier.MaxLoadKg:0} кг, " +
               $"посылка {weightKg:0.0} кг не помещается")
    {
        CourierId = courier.Id;
        FreeKg = courier.MaxLoadKg - currentLoadKg;
    }
}

// ЛР11: автоматический выбор не нашёл ни одного курьера
public class NoCourierAvailableException : DeliveryException
{
    public string ShipmentId { get; }
    public string City { get; }

    public NoCourierAvailableException(Shipment shipment)
        : base($"нет свободного курьера в городе {shipment.City} " +
               $"для посылки {shipment.Id} ({shipment.WeightKg:0.0} кг)")
    {
        ShipmentId = shipment.Id;
        City = shipment.City;
    }
}
