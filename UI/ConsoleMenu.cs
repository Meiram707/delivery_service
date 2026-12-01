
public class ConsoleMenu
{
    private readonly Dictionary<string, MenuCommand> commands =
        new Dictionary<string, MenuCommand>(StringComparer.OrdinalIgnoreCase);
    private readonly TextReader input;
    private readonly TextWriter output;
    private readonly bool echo;

    // ЛР13: журнал непредвиденных ошибок (необязательный). R4 (ЛР14): init — назначается один раз при создании меню
    public IErrorLog? Log { get; init; }    

    public ConsoleMenu(TextReader input, TextWriter output, bool echo = false)
    {
        this.input = input;
        this.output = output;
        this.echo = echo;
        Add(new MenuCommand("help", "help", "список команд", 0, _ => PrintHelp()));
    }

    public void Add(MenuCommand command) => commands.Add(command.Name, command);

    public void Run()
    {
        while (true)
        {
            output.Write("> ");
            string? line = input.ReadLine();
            if (line == null)                
            {
                output.WriteLine();
                break;
            }
            line = line.Trim();
            if (echo)
                output.WriteLine(line);
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (line.Equals("exit", StringComparison.OrdinalIgnoreCase))
                break;
            Execute(line);
        }
    }


    public void Execute(string line)
    {
        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        try
        {
            if (!commands.TryGetValue(parts[0], out MenuCommand? command))
                throw new ValidationException($"неизвестная команда «{parts[0]}», список — help");
            string[] args = parts[1..];
            if (args.Length < command.MinArgs)
                throw new ValidationException($"формат: {command.Usage}");
            command.Handler(args);
        }
        // ЛР13: «лестница» catch — от частного к общему
        catch (DeliveryException ex)                 // наши ошибки: текст уже понятен пользователю
        {
            output.WriteLine($"  ошибка: {ex.Message}");
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
        {                                            // неверный ввод: int.Parse, Range.Parse, Page(0)
            output.WriteLine($"  неверный аргумент: {ex.Message}");
        }
        catch (Exception ex)                         // всё остальное — ошибка программы
        {
            Log?.Write(ex);
            output.WriteLine($"  внутренняя ошибка {ex.GetType().Name}: {ex.Message}");
            if (Log != null)
                output.WriteLine($"  подробности: {Log.Location}");
        }
    }

    private void PrintHelp()
    {
        foreach (MenuCommand c in commands.Values)
            output.WriteLine($"  {c.Usage,-42} {c.Help}");
        output.WriteLine($"  {"exit",-42} сохранить и выйти");
    }
}
