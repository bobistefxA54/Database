using Database.Engine;
using Database.Engine.Commands;
using Database.Engine.Concurrency;
using Database.Cli;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var filePath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : throw new ArgumentException("Storage path is required.");

Console.WriteLine("Database initialized.");
Console.WriteLine($"Persistence file: {filePath}");

var builder = Host.CreateApplicationBuilder();
builder.Services.AddSingleton<Buffer<CommandRequest>>();
builder.Services.AddSingleton(_ => new PersistenceEngine(filePath));
builder.Services.AddSingleton<DatabaseStore>();
builder.Services.AddSingleton<DatabaseEngine>();
builder.Services.AddSingleton<CommandProcessor>();
builder.Services.AddHostedService<PersistenceWorker>();
builder.Services.AddHostedService<CliService>();

await builder.Build().RunAsync();
