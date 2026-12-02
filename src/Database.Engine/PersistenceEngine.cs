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

    public void RepairIncompleteTail()
    {
        // 4 kb blocks
        const int blockSize = 4096;

        using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var buffer = new byte[blockSize];
        var position = stream.Length;

        while (position > 0)
        {
            var bytesToRead = (int)Math.Min(position, blockSize);

            position -= bytesToRead;

            stream.Seek(position, SeekOrigin.Begin);
            stream.ReadExactly(buffer.AsSpan(0, bytesToRead));

            for (int i = bytesToRead - 1; i >= 0; i--)
            {
                if (buffer[i] == '\n')
                {
                    var lastValidPosition = position + i + 1;
                    stream.SetLength(lastValidPosition);
                    stream.Flush(flushToDisk: true);
                    return;
                }
            }
        }

        stream.SetLength(0);
        stream.Flush(flushToDisk: true);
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