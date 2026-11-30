using System.Text;
using Database.Engine;
using Database.Engine.Commands;

var filePath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : throw new ArgumentException("Storage path is required.");

var persistenceEngine = new PersistenceEngine(filePath);
Console.WriteLine("Database initialized.");
Console.WriteLine($"Persistence file: {filePath}");

var databaseStore = new DatabaseStore();
var databaseEngine = new DatabaseEngine(persistenceEngine, databaseStore);
var processor = new CommandProcessor(databaseEngine);

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

while (true)
{
    Console.Write("db> ");
    var input = Console.ReadLine();
    if (input is null) break;
    var result = processor.Execute(input);
    if (result.ShouldExit) break;
    if (result.Output.Length > 0) Console.WriteLine(result.Output);
}