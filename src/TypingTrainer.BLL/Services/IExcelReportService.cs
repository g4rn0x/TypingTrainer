using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public interface IExcelReportService
{
    Task ExportLeaderboardToExcelStreamAsync(IEnumerable<UserLeaderboardEntry> leaderboard, Stream outputStream, CancellationToken cancellationToken = default);
    Task ExportLeaderboardToExcelAsync(IEnumerable<UserLeaderboardEntry> leaderboard, string filePath, CancellationToken cancellationToken = default);
}
