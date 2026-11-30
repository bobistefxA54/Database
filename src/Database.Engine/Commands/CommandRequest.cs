namespace Database.Engine.Commands;

public sealed record CommandRequest(
    string Input,
    TaskCompletionSource<CommandResult> Completion);