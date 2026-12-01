using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

// ЛР14: карта проекта — диаграмма классов Mermaid и замечания, построенные по скомпилированной сборке
public static class ProjectMap
{
    // Служебные типы, которые не относятся к предметной области: запуск, тесты, эксперименты, сама карта.
    // Список один на всех: им пользуются и режим --map, и тесты карты
    public static readonly string[] ServiceTypes =
    {
        "Program", "SelfTests", "Check", "TestFailedException", "FixedClock",
        "ErrorExperiments", "LinqExperiments", "ProjectMap"
    };

    // Типы проекта: свои, не вложенные, без сгенерированных компилятором и без служебных
    public static List<Type> ProjectTypes(Assembly assembly, params string[] skip) =>
        assembly.GetTypes()
            .Where(t => !t.IsNested && !t.Name.StartsWith('<'))
            .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), false))
            .Where(t => !skip.Contains(t.Name))
            .OrderBy(t => t.Name)
            .ToList();

    // Имя для Mermaid: Range`1 → Range~T~
    public static string Name(Type t)
    {
        if (!t.IsGenericType) return t.Name;
        string bare = t.Name[..t.Name.IndexOf('`')];
        return $"{bare}~{string.Join(",", t.GetGenericArguments().Select(a => a.Name))}~";
    }

    public static string ToMermaid(IReadOnlyCollection<Type> types)
    {
        var known = types.Select(Definition).ToHashSet();
        var text = new StringBuilder("classDiagram\n");
        foreach (Type t in types)
        {
            text.AppendLine($"    class {Name(t)}");
            string? kind = Stereotype(t);
            if (kind != null)
                text.AppendLine($"    <<{kind}>> {Name(t)}");

            // наследование: свой базовый класс или внешний, кроме object и служебных
            Type? b = t.BaseType;
            if (b != null && b != typeof(object) && b != typeof(ValueType) && b != typeof(Enum))
                text.AppendLine($"    {Name(Definition(b))} <|-- {Name(t)}");

            // TODO А (выполнено): реализация интерфейсов проекта — строка "    IИнтерфейс <|.. Класс".
            // OwnInterfaces — только объявленные у самого типа; Definition — чтобы IRepository<Shipment> совпал с IRepository<T>
            foreach (Type i in OwnInterfaces(t).Where(i => known.Contains(Definition(i))))
                text.AppendLine($"    {Name(Definition(i))} <|.. {Name(t)}");

            // ассоциации: публичные свойства, тип которых — класс проекта или коллекция таких классов
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                (Type? target, bool many) = Target(p.PropertyType);
                if (target != null && known.Contains(Definition(target)) && target != t)
                    text.AppendLine($"    {Name(t)} --> \"{(many ? "*" : "1")}\" {Name(Definition(target))} : {p.Name}");
            }
        }
        return text.ToString();
    }

    // Замечания, которые можно найти автоматически; каждое потом проверяется глазами
    public static List<string> Warnings(IEnumerable<Type> types)
    {
        var result = new List<string>();
        foreach (Type t in types.Where(t => t.IsClass))
        {
            const BindingFlags own = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (FieldInfo f in t.GetFields(own).Where(f => !f.IsLiteral && !(f.IsStatic && f.IsInitOnly)))
                result.Add($"публичное поле: {t.Name}.{f.Name} — снаружи можно записать что угодно");
            foreach (PropertyInfo p in t.GetProperties(own))
                if (p.SetMethod is { IsPublic: true } set && !IsInitOnly(set))
                    result.Add($"публичный set: {t.Name}.{p.Name} — правило изменения обходится");

            // TODO Б (выполнено): исключение, которое наследует Exception напрямую, а не DeliveryException.
            // Сравниваем BaseType: t — это объект Type, а не исключение, поэтому «t is Exception» было бы всегда ложью
            if (t.BaseType == typeof(Exception) && t.Name != nameof(DeliveryException))
                result.Add($"исключение {t.Name} наследует Exception, а не {nameof(DeliveryException)} — меню покажет его как внутреннюю ошибку");
        }
        return result;
    }

    private static Type Definition(Type t) => t.IsGenericType ? t.GetGenericTypeDefinition() : t;

    private static string? Stereotype(Type t) =>
        t.IsInterface ? "interface"
        : t.IsEnum ? "enumeration"
        : t.IsAbstract && t.IsSealed ? "static"
        : t.IsAbstract ? "abstract"
        : t.GetProperty("EqualityContract", BindingFlags.NonPublic | BindingFlags.Instance) != null ? "record"
        : null;

    // Интерфейсы, объявленные у самого типа, а не унаследованные от базового класса или других интерфейсов
    private static IEnumerable<Type> OwnInterfaces(Type t)
    {
        Type[] all = t.GetInterfaces();
        var inherited = (t.BaseType?.GetInterfaces() ?? Type.EmptyTypes)
            .Concat(all.SelectMany(i => i.GetInterfaces()));
        return all.Except(inherited);
    }

    // T → (T, false); List<T>, IReadOnlyList<T>, T[] → (T, true)
    private static (Type?, bool) Target(Type type)
    {
        if (type == typeof(string)) return (null, false);
        if (type.IsArray) return (type.GetElementType(), true);
        Type? seq = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return seq != null ? (seq.GetGenericArguments()[0], true) : (type, false);
    }

    // init-сеттер помечен модификатором IsExternalInit
    private static bool IsInitOnly(MethodInfo set) =>
        set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
}
