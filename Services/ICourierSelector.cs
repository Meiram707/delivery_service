// Курьер-кандидат и его текущая загрузка. FreeKg вычисляется, а не хранится
public record CourierLoad(Courier Courier, decimal LoadKg)
{
    public decimal FreeKg => Courier.MaxLoadKg - LoadKg;
}

// Стратегия выбора курьера: из непустого списка подходящих выбрать одного
public interface ICourierSelector
{
    string Name { get; }
    CourierLoad Choose(IReadOnlyList<CourierLoad> candidates);
}
