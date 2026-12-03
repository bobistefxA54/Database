using System.Buffers;
using System.Buffers.Text;
using System.IO.Hashing;
using System.Text;

namespace Database.Engine;

public class PersistenceEngine : IDisposable
{
    private const int ChecksumLength = 8;
    private const int SeparatorLength = 1;
    private const int DelimiterLength = 1;

    private const int PayloadOffset = ChecksumLength + SeparatorLength;

    private const int MinimumRecordLength = PayloadOffset + 1;

    private const byte Separator = (byte)' ';
    private const byte Delimiter = (byte)'\n';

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

        int payloadLength = Encoding.UTF8.GetByteCount(record);
        int totalLength = ChecksumLength + SeparatorLength + payloadLength + DelimiterLength;
        var buffer = new byte[totalLength].AsSpan();

        // this doesn't allocate a collection or copy any bytes, it simply creates a view into the buffer where the record bytes are
        var payload = buffer.Slice(start: 9, payloadLength);
        Encoding.UTF8.GetBytes(record, payload);

        uint checksum = Crc32.HashToUInt32(payload);

        var checksumDestination = buffer.Slice(0, 8);

        bool success = Utf8Formatter.TryFormat(
            checksum,
            checksumDestination,
            out int _,
            new StandardFormat('X', 8));

        if (!success)
        {
            throw new InvalidDataException("Failed to format checksum.");
        }

        // expected record layout is [0..7] - checksum; [8] - space; [9..(9 + record.Length - 1)] - record; [^1] - newline (delimiter) byte
        buffer[8] = Separator;
        buffer[^1] = Delimiter;

        _fileStream.Write(buffer);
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
                int delimiterIndex = remainingBytes.Span.IndexOf(Delimiter);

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
        if (span.Length < MinimumRecordLength)
        {
            throw new InvalidDataException("Record is too short.");
        }

        if (span[8] != Separator)
        {
            throw new InvalidDataException("Invalid checksum separator.");
        }

        var checksumBytes = span[..ChecksumLength];
        var recordBytes = span[PayloadOffset..];

        uint checksum = Crc32.HashToUInt32(recordBytes);

        bool success = Utf8Parser.TryParse(
            checksumBytes,
            out uint storedChecksum,
            out int bytesConsumed,
            'X');

        if (!success || bytesConsumed != 8)
        {
            throw new InvalidDataException("Malformed checksum.");
        }

        if (checksum != storedChecksum)
        {
            throw new InvalidDataException("Malformed data. Checksum doesn't match.");
        }

        return Encoding.UTF8.GetString(recordBytes);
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