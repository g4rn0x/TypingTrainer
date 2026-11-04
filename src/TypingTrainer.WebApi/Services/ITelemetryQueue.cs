using TypingTrainer.Domain.Entities;

namespace TypingTrainer.WebApi.Services;

public record TelemetryBatch(long ResultId, IReadOnlyList<KeystrokeTelemetry> Telemetry);

public interface ITelemetryQueue
{
    ValueTask EnqueueAsync(TelemetryBatch batch, CancellationToken cancellationToken = default);
    IAsyncEnumerable<TelemetryBatch> DequeueAllAsync(CancellationToken cancellationToken = default);
}

