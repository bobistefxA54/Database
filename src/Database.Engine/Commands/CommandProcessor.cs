namespace Database.Engine.Commands;

public sealed record CommandResult(string Output, bool ShouldExit = false);

public sealed class CommandProcessor(DatabaseEngine engine)
{
    public CommandResult Execute(string input)
    {
        var line = input.Trim();
        if (line.Length == 0) return new("ERR unknown command");
        var separator = line.IndexOfAny([' ', '\t']);
        var command = separator < 0 ? line : line[..separator];
        var arguments = separator < 0 ? string.Empty : line[(separator + 1)..].TrimStart();

        if (!Enum.TryParse<Command>(command, ignoreCase: true, out var parsedCommand) || !Enum.IsDefined(parsedCommand))
            return new("ERR unknown command");

        switch (parsedCommand)
        {
            case Command.Set:
            {
                var keyEnd = arguments.IndexOfAny([' ', '\t']);
                if (keyEnd < 1 || keyEnd == arguments.Length - 1) return WrongArguments();
                var key = arguments[..keyEnd];
                var value = arguments[(keyEnd + 1)..].TrimStart();
                if (value.Length == 0) return WrongArguments();
                engine.Set(key, value);
                return new("OK");
            }
            case Command.Get: return WithKey(arguments, key => engine.TryGet(key, out var value) ? value : "(nil)");
            case Command.Del: return WithKey(arguments, key => engine.Delete(key) ? "1" : "0");
            case Command.Exists: return WithKey(arguments, key => engine.Exists(key) ? "1" : "0");
            case Command.Keys: return arguments.Length == 0 ? new(string.Join(Environment.NewLine, engine.Keys)) : WrongArguments();
            case Command.DbSize: return arguments.Length == 0 ? new(engine.Count.ToString()) : WrongArguments();
            case Command.FlushAll:
                if (arguments.Length != 0) return WrongArguments();
                engine.Clear();
                return new("OK");
            case Command.Ping: return arguments.Length == 0 ? new("PONG") : WrongArguments();
            case Command.Help: return arguments.Length == 0 ? new(FormatHelp()) : WrongArguments();
            case Command.Exit: return arguments.Length == 0 ? new(string.Empty, true) : WrongArguments();
            default: return new("ERR unknown command");
        }
    }

    private static CommandResult WithKey(string arguments, Func<string, string> action) =>
        arguments.Length == 0 || arguments.Any(char.IsWhiteSpace) ? WrongArguments() : new(action(arguments));

    private static string FormatHelp() => string.Join("\n", Enum.GetValues<Command>().Select(command =>
    {
        var name = command.ToString().ToUpperInvariant();
        var arguments = Arguments.Values[command];
        return arguments.Length == 0 ? name : $"{name} {arguments}";
    }));

    private static CommandResult WrongArguments() => new("ERR wrong number of arguments");
}
