namespace Database.Engine.Commands;

public static class Extensions
{
    public static Category GetCategory(this Command command)
        => command switch
        {
            Command.Set or
                Command.Del or
                Command.FlushAll => Category.Write,

            Command.Get or
                Command.Exists or
                Command.Keys or
                Command.DbSize => Category.Read,

            Command.Ping => Category.Server,

            Command.Help or
                Command.Exit => Category.Client,

            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };

    public static bool IsPersistable(this Command command)
        => command.GetCategory() == Category.Write;
}