// Первый подходящий в порядке справочника
public class FirstFitSelector : ICourierSelector
{
    public string Name => "first";

    public CourierLoad Choose(IReadOnlyList<CourierLoad> candidates) => candidates[0];
}

// Наименее загруженный (при равенстве — первый по справочнику)
public class LeastLoadedSelector : ICourierSelector
{
    public string Name => "least";

    public CourierLoad Choose(IReadOnlyList<CourierLoad> candidates)
        => candidates.MinBy(c => c.LoadKg)!;
}

// Адаптер «делегат → интерфейс»: стратегия задаётся одной лямбдой
public class DelegateSelector : ICourierSelector
{
    private readonly Func<IReadOnlyList<CourierLoad>, CourierLoad> choose;

    public string Name { get; }

    public DelegateSelector(string name, Func<IReadOnlyList<CourierLoad>, CourierLoad> choose)
    {
        Name = name;
        this.choose = choose ?? throw new ArgumentNullException(nameof(choose));
    }

    public CourierLoad Choose(IReadOnlyList<CourierLoad> candidates) => choose(candidates);
}
