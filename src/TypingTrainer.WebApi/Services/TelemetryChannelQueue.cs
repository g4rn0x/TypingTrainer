using System.Threading.Channels;

namespace TypingTrainer.WebApi.Services;

public class TelemetryChannelQueue : ITelemetryQueue
{
    private readonly Channel<TelemetryBatch> _channel;

    public TelemetryChannelQueue(int capacity = 500)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = false,
            SingleReader = true
        };

        _channel = Channel.CreateBounded<TelemetryBatch>(options);
    }

    public ValueTask EnqueueAsync(TelemetryBatch batch, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(batch, cancellationToken);
    }

    public IAsyncEnumerable<TelemetryBatch> DequeueAllAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}

