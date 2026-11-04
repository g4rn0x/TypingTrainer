using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.BackgroundServices;

public class ExpiredCodesCleanupWorker : BackgroundService
{
    private readonly IVerificationCodeStore _codeStore;
    private readonly ILogger<ExpiredCodesCleanupWorker> _logger;

    public ExpiredCodesCleanupWorker(
        IVerificationCodeStore codeStore,
        ILogger<ExpiredCodesCleanupWorker> logger)
    {
        _codeStore = codeStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var removed = _codeStore.CleanupExpiredCodes();
                if (removed > 0)
                {
                    _logger.LogInformation("Очищено {Count} истекших проверочных кодов регистрации.", removed);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Ошибка при периодической очистке истекших кодов.");
            }
        }
    }
}

