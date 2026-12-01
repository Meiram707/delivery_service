// ЛР13: исключения службы доставки — все наследуют DeliveryException из ЛР11

// Ошибка ввода: неизвестная команда, отчёт, условие, аргумент
public class ValidationException : DeliveryException
{
    public ValidationException(string message, Exception? inner = null) : base(message, inner) { }
}

// Не найден объект: посылка, курьер, файл
public class NotFoundException : DeliveryException
{
    public string Kind { get; }
    public string Key { get; }

    public NotFoundException(string kind, string key, Exception? inner = null)
        : base($"не найдено: {kind} «{key}»", inner)
    {
        Kind = kind;
        Key = key;
    }
}

// Ошибка в файле данных: запоминаем, где именно
public class DataFormatException : DeliveryException
{
    public string FileName { get; }
    public int LineNumber { get; }

    public DataFormatException(string fileName, int lineNumber, string message, Exception? inner = null)
        : base($"{Path.GetFileName(fileName)}, строка {lineNumber}: {message}", inner)
    {
        FileName = fileName;
        LineNumber = lineNumber;
    }
}
