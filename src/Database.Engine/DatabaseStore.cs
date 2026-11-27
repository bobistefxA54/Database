using System.Diagnostics.CodeAnalysis;

namespace Database.Engine;

public sealed class DatabaseStore
{
    private readonly Dictionary<string, string> _entries = new();

    public void Set(string key, string value) => _entries[key] = value;
    public bool TryGet(string key, [NotNullWhen(true)] out string? value) => _entries.TryGetValue(key, out value);
    public bool Delete(string key) => _entries.Remove(key);
    public bool Exists(string key) => _entries.ContainsKey(key);
    public IReadOnlyCollection<string> Keys => _entries.Keys.ToArray();
    public int Count => _entries.Count;
    public void Clear() => _entries.Clear();
}