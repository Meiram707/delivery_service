using System.Text;

// ЛР13: запись «всё или ничего» — старый файл заменяется только целиком готовым новым
public static class SafeFile
{
    public static void WriteAllLines(string path, IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        string full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        string temp = full + ".tmp";
        try
        {
            using (var writer = new StreamWriter(temp, append: false, new UTF8Encoding(true)))
            {
                foreach (string line in lines)      // lines может быть ленивым запросом!
                    writer.WriteLine(line);
            }                                       // здесь writer закрыт, данные на диске
            File.Move(temp, full, overwrite: true); // замена одним действием
        }
        catch
        {
            File.Delete(temp);                      // мусор не оставляем
            throw;                                  // и ошибку не глотаем
        }
    }
}
