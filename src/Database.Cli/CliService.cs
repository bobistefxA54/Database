using System.Text;
using Database.Engine.Commands;
using Database.Engine.Concurrency;
using Microsoft.Extensions.Hosting;

namespace Database.Cli;

public sealed class CliService(
    Buffer<CommandRequest> buffer,
    IHostApplicationLifetime applicationLifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        Console.WriteLine("Database initialized.");
        Console.Write("db> ");

        while (!stoppingToken.IsCancellationRequested)
        {
            var input = await Console.In.ReadLineAsync(stoppingToken);
            if (input is null)
                break;

            var completion = new TaskCompletionSource<CommandResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            await buffer.WriteAsync(new CommandRequest(input, completion), stoppingToken);
            var result = await completion.Task.WaitAsync(stoppingToken);

            if (result.Output.Length > 0)
                Console.WriteLine(result.Output);

            if (result.ShouldExit)
                break;

            Console.Write("db> ");
        }

        applicationLifetime.StopApplication();
    }
}
