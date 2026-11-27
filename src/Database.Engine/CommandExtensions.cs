namespace Database.Engine;

public static class CommandExtensions
{
    public static CommandCategory GetCategory(this Command command)
        => command switch
        {
            Command.Set or
                Command.Del or
                Command.FlushAll => CommandCategory.Write,

            Command.Get or
                Command.Exists or
                Command.Keys or
                Command.DbSize => CommandCategory.Read,

            Command.Ping => CommandCategory.Server,

            Command.Help or
                Command.Exit => CommandCategory.Client,

            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };

    public static bool IsPersistable(this Command command)
        => command.GetCategory() == CommandCategory.Write;
}