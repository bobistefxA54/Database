using BenchmarkDotNet.Attributes;
using Database.Engine;

namespace Database.Benchmarks;

[MemoryDiagnoser]
public class DatabaseBenchmarks
{
    private const int OperationCount = 1_000;
    private const int RecoveryRecordCount = 1_000;
    private const int ValueLength = 64;

    private readonly string[] _keys = CreateKeys(OperationCount);
    private readonly string[] _values = CreateValues(OperationCount);
    private readonly string[] _recoveryLog = CreateRecoveryLog(RecoveryRecordCount);
    private DatabaseStore _getStore = null!;
    private string _durablePath = null!;
    private string _recoveryPath = null!;

    [GlobalSetup]
    public void Setup()
    {
        _getStore = CreatePopulatedStore(_keys, _values);
        _durablePath = CreateTemporaryPath();
        _recoveryPath = CreateTemporaryPath();
        File.WriteAllLines(_recoveryPath, _recoveryLog);
    }

    [IterationSetup(Target = nameof(InMemorySet))]
    public void SetupInMemorySet() => _setStore = new DatabaseStore();

    [Benchmark(OperationsPerInvoke = OperationCount)]
    public void InMemorySet()
    {
        for (var i = 0; i < OperationCount; i++)
            _setStore.Set(_keys[i], _values[i]);
    }

    [Benchmark(OperationsPerInvoke = OperationCount)]
    public void InMemoryGet()
    {
        for (var i = 0; i < OperationCount; i++)
        {
            if (!_getStore.TryGet(_keys[i], out _))
                throw new InvalidOperationException("Expected benchmark key was not found.");
        }
    }

    [Benchmark(OperationsPerInvoke = OperationCount)]
    public void DurableSet()
    {
        if (File.Exists(_durablePath))
            File.Delete(_durablePath);
        using var persistence = new PersistenceEngine(_durablePath);
        var engine = new DatabaseEngine(persistence, new DatabaseStore());
        for (var i = 0; i < OperationCount; i++)
            engine.Set(_keys[i], _values[i]);
    }

    [Benchmark(OperationsPerInvoke = RecoveryRecordCount)]
    public void StartupRecovery()
    {
        using var persistence = new PersistenceEngine(_recoveryPath);
        _ = new DatabaseEngine(persistence, new DatabaseStore());
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (File.Exists(_durablePath))
            File.Delete(_durablePath);
        if (File.Exists(_recoveryPath))
            File.Delete(_recoveryPath);
    }

    private DatabaseStore _setStore = null!;

    private static string[] CreateKeys(int count)
    {
        var keys = new string[count];
        for (var i = 0; i < count; i++)
            keys[i] = $"key-{i:D6}";
        return keys;
    }

    private static string[] CreateValues(int count) =>
        Enumerable.Repeat(new string('v', ValueLength), count).ToArray();

    private static string[] CreateRecoveryLog(int count)
    {
        var value = new string('v', ValueLength);
        var lines = new string[count];
        for (var i = 0; i < count; i++)
            lines[i] = $"SET key-{i:D6} {value}";
        return lines;
    }

    private static DatabaseStore CreatePopulatedStore(string[] keys, string[] values)
    {
        var store = new DatabaseStore();
        for (var i = 0; i < keys.Length; i++)
            store.Set(keys[i], values[i]);
        return store;
    }

    private static string CreateTemporaryPath() =>
        Path.Combine(Path.GetTempPath(), $"database-benchmark-{Guid.NewGuid():N}.log");
}
