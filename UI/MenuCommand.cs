// Описание одной команды меню. Handler — делегат: что сделать с аргументами
public record MenuCommand(string Name, string Usage, string Help, int MinArgs,
                          Action<string[]> Handler);
