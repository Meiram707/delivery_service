using System.Text;

// ЛР13: журнал непредвиденных ошибок — для разработчика, не для пользователя
public class ErrorLog : IErrorLog
{
    public string FilePath { get; }
    public string Location => FilePath;          // R5: реализация интерфейса

    public ErrorLog(string filePath) => FilePath = Path.GetFullPath(filePath);

    public void Write(Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        var text = new StringBuilder();
        text.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}");
        // TODO А (выполнено): для каждой причины (InnerException) — строка " причина: Тип: сообщение"
        for (Exception? e = ex.InnerException; e != null; e = e.InnerException)
            text.AppendLine($" причина: {e.GetType().Name}: {e.Message}");
        text.AppendLine(ex.StackTrace ?? " (стек пуст)");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.AppendAllText(FilePath, text.ToString(), Encoding.UTF8);
        }
        catch (Exception io) when (io is IOException or UnauthorizedAccessException)
        {
            // журнал не должен ронять программу: сообщаем и продолжаем
            Console.Error.WriteLine($" не удалось записать журнал: {io.Message}");
        }
    }

    // ЛР13, шаг 6.3: последние n записей — только строки, начинающиеся с «[»
    public List<string> LastEntries(int n)
    {
        if (n < 1)
            throw new ArgumentOutOfRangeException(nameof(n), "n должно быть не меньше 1");
        try
        {
            return File.ReadLines(FilePath)
                .Where(line => line.StartsWith('['))
                .TakeLast(n)
                .ToList();
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new List<string>();     // журнала ещё нет — это не ошибка
        }
    }
}
