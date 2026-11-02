using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.DAL.Repositories;

public interface ITypingResultRepository
{
    Task<long> SaveSessionResultAsync(TypingResult result, CancellationToken cancellationToken = default);
    Task SaveKeystrokeTelemetryBulkAsync(long resultId, IEnumerable<KeystrokeTelemetry> telemetryItems, CancellationToken cancellationToken = default);
    Task<List<UserLeaderboardEntry>> GetLeaderboardAsync(int? dictionaryId = null, CancellationToken cancellationToken = default);
    Task<List<TypingResult>> GetUserHistoryAsync(int userId, int limit = 30, CancellationToken cancellationToken = default);
}

