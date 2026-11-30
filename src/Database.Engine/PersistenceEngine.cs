using System.Text;

namespace Database.Engine;

public class PersistenceEngine : IDisposable
{
    private readonly string _filePath;
    private FileStream? _fileStream;

    public PersistenceEngine(string filePath)
    {
        _filePath = filePath;
    }
    
    public void Open()
    {
        _fileStream = new FileStream(_filePath, FileMode.Append, FileAccess.Write, FileShare.None);
    }

    public void Append(string record)
    {
        if (_fileStream is null)
            throw new InvalidOperationException("Persistence engine is not open.");

        var bytes = Encoding.UTF8.GetBytes($"{record}\n");

        _fileStream.Write(bytes);
    }

    public IEnumerable<string> ReadLines()
    {
        if (!File.Exists(_filePath))
            return Enumerable.Empty<string>();

        return File.ReadLines(_filePath);
    }

    public void Flush()
    {
        _fileStream?.Flush(flushToDisk: true);
    }

    public void Dispose()
    {
        _fileStream?.Dispose();
    }
}