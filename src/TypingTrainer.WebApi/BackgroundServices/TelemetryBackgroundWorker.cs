using TypingTrainer.DAL.Repositories;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.BackgroundServices;

public class TelemetryBackgroundWorker : BackgroundService
{
    private readonly ITelemetryQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelemetryBackgroundWorker> _logger;

    public TelemetryBackgroundWorker(
        ITelemetryQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<TelemetryBackgroundWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Фоновый обработчик телеметрии запущен.");

        try
        {
            await foreach (var batch in _queue.DequeueAllAsync(stoppingToken))
            {
                if (batch.Telemetry.Count == 0)
                    continue;

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<ITypingResultRepository>();

                    await repo.SaveKeystrokeTelemetryBulkAsync(batch.ResultId, batch.Telemetry, stoppingToken);

                    _logger.LogInformation("Успешно сохранено {Count} событий телеметрии для сессии #{ResultId}",
                        batch.Telemetry.Count, batch.ResultId);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "Ошибка фонового сохранения телеметрии для сессии #{ResultId}", batch.ResultId);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Фоновый обработчик телеметрии корректно остановлен.");
        }
    }
}

