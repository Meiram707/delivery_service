// ЛР11: команды меню, вынесенные из Program.cs
public static class DeliveryCommands
{
    public static void Register(ConsoleMenu menu, DeliveryService service, ShipmentHistory history)
    {
        menu.Add(new MenuCommand("list", "list [город]", "посылки (все или по городу)", 0, a =>
        {
            IEnumerable<Shipment> query = service.Shipments;
            if (a.Length > 0)
                query = query.Where(s => s.City.Equals(a[0], StringComparison.OrdinalIgnoreCase));
            foreach (Shipment s in query)
                Console.WriteLine($"  {s} | {s.Status}");
        }));

        menu.Add(new MenuCommand("find", "find <номер>", "найти посылку", 1, a =>
        {
            Shipment s = service.Find(a[0]);
            Console.WriteLine($"  {s.Id}: {s.Recipient}, {s.City}, {s.Status}, курьер {s.CourierId ?? "—"}");
        }));

        menu.Add(new MenuCommand("add", "add <вид> <кому> <город> <вес> <км> […]",
            "оформить посылку", 5, a =>
        {
            Shipment s = service.Register(ShipmentCsv.FromFields(a));
            Console.WriteLine($"  оформлена {s}");
        }));

        menu.Add(new MenuCommand("send", "send <номер> <курьер|auto>", "передать курьеру", 2, a =>
        {
            if (a[1].Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                Courier c = service.SendAuto(a[0]);
                Console.WriteLine($"  {a[0]} → курьер {c.Id} ({c.Name}), " +
                                  $"стратегия {service.Selector.Name}, в пути");
            }
            else
            {
                service.Send(a[0], a[1]);
                Console.WriteLine($"  {a[0]} → курьер {a[1]}, в пути");
            }
        }));

        menu.Add(new MenuCommand("deliver", "deliver <номер>", "отметить доставку", 1, a =>
        {
            service.Deliver(a[0]);
            Console.WriteLine($"  {a[0]} доставлена");
        }));

        menu.Add(new MenuCommand("cancel", "cancel <номер>", "отменить оформленную", 1, a =>
        {
            service.Cancel(a[0]);
            Console.WriteLine($"  {a[0]} отменена, посылок: {service.Shipments.Count}");
        }));

        menu.Add(new MenuCommand("couriers", "couriers", "курьеры и их загрузка", 0, _ =>
        {
            foreach (Courier c in service.Couriers)
                Console.WriteLine($"  {c} | везёт {service.CurrentLoad(c.Id):0.0} кг");
        }));

        menu.Add(new MenuCommand("sort", "sort <cost|days|weight> [desc]", "сортировка посылок", 1, a =>
        {
            IComparer<Shipment> comparer = ShipmentSorting.Get(a[0]);
            if (a.Length > 1 && a[1].Equals("desc", StringComparison.OrdinalIgnoreCase))
                comparer = new ReverseComparer<Shipment>(comparer);
            foreach (Shipment s in service.Shipments.OrderBy(x => x, comparer))
                Console.WriteLine($"  {s} | {s.Status}");
        }));

        menu.Add(new MenuCommand("history", "history <номер>", "события посылки за этот запуск", 1, a =>
        {
            IReadOnlyList<string> lines = history.Of(a[0]);
            if (lines.Count == 0)
                Console.WriteLine($"  {a[0]}: событий за этот запуск нет");
            foreach (string line in lines)
                Console.WriteLine($"  {a[0]}: {line}");
        }));
    }
}
