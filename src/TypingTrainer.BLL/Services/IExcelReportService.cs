using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public interface IExcelReportService
{
    Task ExportLeaderboardToExcelAsync(IEnumerable<UserLeaderboardEntry> leaderboard, string filePath, CancellationToken cancellationToken = default);
}

