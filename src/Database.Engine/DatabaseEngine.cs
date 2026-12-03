using System.Diagnostics.CodeAnalysis;
using Database.Engine.Commands;

namespace Database.Engine;

public sealed class DatabaseEngine
{
    private readonly PersistenceEngine _persistenceEngine;
    private readonly DatabaseStore _databaseStore;

    public DatabaseEngine(PersistenceEngine persistenceEngine, DatabaseStore databaseStore)
    {
        _persistenceEngine = persistenceEngine;
        _databaseStore = databaseStore;
        
        _persistenceEngine.RepairIncompleteTail();
        
        Recover();
        _persistenceEngine.Open();
    }
    
    public void Set(string key, string value)
    {
        _persistenceEngine.Append($"SET {key} {value}");
        _databaseStore.Set(key, value);
    }

    public bool TryGet(string key, [NotNullWhen(true)] out string? value)
        => _databaseStore.TryGet(key, out value);

    public bool Delete(string key)
    {
        if (!_databaseStore.Exists(key))
            return false;

        _persistenceEngine.Append($"DEL {key}");

        return _databaseStore.Delete(key);
    }

    public bool Exists(string key)
        => _databaseStore.Exists(key);

    public IReadOnlyCollection<string> Keys
        => _databaseStore.Keys;

    public int Count
        => _databaseStore.Count;

    public void Clear()
    {
        _persistenceEngine.Append("FLUSHALL");
        _databaseStore.Clear();
    }

    private void Recover()
    {
        var records = _persistenceEngine.ReadLines();
        foreach (var record in records)
        {
            var args = record.Split(' ', 3);

            if (!Enum.TryParse<Command>(args[0], true, out var command))
            {
                throw new InvalidDataException($"Invalid command in persistence log: {record}");
            }

            switch (command)
            {
                case Command.Set when args.Length == 3:
                    _databaseStore.Set(args[1], args[2]);
                    break;

                case Command.Del when args.Length == 2:
                    _databaseStore.Delete(args[1]);
                    break;

                case Command.FlushAll when args.Length == 1:
                    _databaseStore.Clear();
                    break;

                default:
                    throw new InvalidDataException($"Invalid persistence record: {record}");
            }
        }
    }
}