using System.Collections.Frozen;
using Database.Engine.Commands;

namespace Database.Engine;

public static class HelpArgs
{
    private const string Key = "key";
    private const string Value = "value";

    public static FrozenDictionary<Command, string> CommandArguments = new Dictionary<Command, string>()
    {
        [Command.Set] = $"{Key} {Value}",
        [Command.Get] = $"{Key}",
        [Command.Del] = $"{Key}",
    }.ToFrozenDictionary();
}