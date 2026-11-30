using System.Collections.Frozen;

namespace Database.Engine.Commands;

public static class Arguments
{
    private const string Key = "key";
    private const string Value = "value";

    public static readonly FrozenDictionary<Command, string> Values = new Dictionary<Command, string>
    {
        [Command.Set] = $"{Key} {Value}",
        [Command.Get] = Key,
        [Command.Del] = Key,
        [Command.Exists] = Key,
        [Command.Keys] = string.Empty,
        [Command.DbSize] = string.Empty,
        [Command.FlushAll] = string.Empty,
        [Command.Ping] = string.Empty,
        [Command.Help] = string.Empty,
        [Command.Exit] = string.Empty,
    }.ToFrozenDictionary();
}
