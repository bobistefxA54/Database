using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;

namespace Database.Engine.Concurrency;

public sealed class Buffer<T>
{
    private readonly Channel<T> _channel;

    public Buffer()
    {
        _channel = Channel.CreateBounded<T>(new BoundedChannelOptions(10_000)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
        });
    }

    public ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.WaitToReadAsync(cancellationToken);
    }

    public bool TryWrite(T value)
    {
        return _channel.Writer.TryWrite(value);
    }

    public ValueTask WriteAsync(T value, CancellationToken cancellationToken)
    {
        return _channel.Writer.WriteAsync(value, cancellationToken);
    }

    public bool TryRead([NotNullWhen(true)] out T? value)
    {
        return _channel.Reader.TryRead(out value);
    }
}
