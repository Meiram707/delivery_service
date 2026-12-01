// R5 (ЛР14): меню зависит от этого интерфейса, а не от файлового ErrorLog —
// в тесте можно подставить журнал в памяти, а в будущем — журнал в базе или в сети
public interface IErrorLog
{
    string Location { get; }                     // где искать записи: путь к файлу, адрес и т. п.
    void Write(Exception ex);
    List<string> LastEntries(int n);
}
