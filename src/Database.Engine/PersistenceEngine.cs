using System.Buffers;
using System.Text;

namespace Database.Engine;

public class PersistenceEngine : IDisposable
{
    private const int TailRepairBatchSize = 4096;
    private const int RecordRecoveryBatchSize = 4096;
    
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
        {
            yield break;
        }

        using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.None);

        var buffer = new byte[RecordRecoveryBatchSize];
        var bytesRead = stream.Read(buffer);

        var bufferWriter = new ArrayBufferWriter<byte>();

        while (bytesRead > 0)
        {
            var remainingBytes = buffer.AsMemory(0, bytesRead);

            while (!remainingBytes.IsEmpty)
            {
                int delimiterIndex = remainingBytes.Span.IndexOf((byte)'\n');

                if (delimiterIndex == -1)
                {
                    bufferWriter.Write(remainingBytes.Span);
                    break;
                }

                if (bufferWriter.WrittenCount > 0)
                {
                    bufferWriter.Write(remainingBytes.Span[..delimiterIndex]);
                    yield return ProcessRecord(bufferWriter.WrittenSpan);
                    bufferWriter.ResetWrittenCount();
                }
                else
                {
                    yield return ProcessRecord(remainingBytes.Span[..delimiterIndex]);
                }

                remainingBytes = remainingBytes[(delimiterIndex + 1)..];
            }

            bytesRead = stream.Read(buffer);
        }

        if (bufferWriter.WrittenCount > 0)
        {
            throw new InvalidDataException("Unexpected incomplete record at the end of the persistence file.");
        }
    }

    private string ProcessRecord(ReadOnlySpan<byte> span)
    {
        var record = Encoding.UTF8.GetString(span);
        return record;
    }

    public void RepairIncompleteTail()
    {
        using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var buffer = new byte[TailRepairBatchSize];
        var position = stream.Length;

        while (position > 0)
        {
            var bytesToRead = (int)Math.Min(position, TailRepairBatchSize);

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