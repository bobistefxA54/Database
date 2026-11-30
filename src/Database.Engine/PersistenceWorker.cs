using Database.Engine.Commands;
using Database.Engine.Concurrency;
using Microsoft.Extensions.Hosting;

namespace Database.Engine;

public class PersistenceWorker(
    Buffer<CommandRequest> buffer,
    CommandProcessor commandProcessor,
    PersistenceEngine persistenceEngine) : BackgroundService
{
    private const int MaxBatchSize = 100;
    private readonly List<(CommandRequest, CommandResult)> _batch = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested && await buffer.WaitToReadAsync(stoppingToken))
        {
            while (_batch.Count < MaxBatchSize && buffer.TryRead(out var request))
            {
                var result = commandProcessor.Execute(request.Input);
                _batch.Add((request, result));
            }
            
            persistenceEngine.Flush();

            foreach (var (request, result) in _batch)
            {
                request.Completion.TrySetResult(result);
            }
            
            _batch.Clear();
        }
    }
}
