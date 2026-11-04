using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Models;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public static class LeaderboardEndpoints
{
    private static readonly SemaphoreSlim ExcelExportSemaphore = new(2, 2);

    private class LeaderboardComparer : IComparer<UserLeaderboardEntry>
    {
        public int Compare(UserLeaderboardEntry? x, UserLeaderboardEntry? y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return 1;
            if (y == null) return -1;

            var wpmCompare = y.BestNetWpm.CompareTo(x.BestNetWpm);
            if (wpmCompare != 0) return wpmCompare;

            return y.BestAccuracy.CompareTo(x.BestAccuracy);
        }
    }

    public static IEndpointRouteBuilder MapLeaderboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Leaderboard");

        group.MapGet("/leaderboard", async (
            [FromQuery] string? category,
            [FromQuery] string? difficulty,
            [FromQuery] string? language,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            ITypingResultRepository resultRepo,
            IAlgorithmService algorithmService,
            CancellationToken ct) =>
        {
            var all = await resultRepo.GetLeaderboardAsync(null, ct);
            var filtered = all.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(category))
            {
                filtered = filtered.Where(e => string.Equals(e.ModeDisplayName, category, StringComparison.OrdinalIgnoreCase) ||
                                               string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(difficulty))
            {
                filtered = filtered.Where(e => string.Equals(e.DifficultyDisplayName, difficulty, StringComparison.OrdinalIgnoreCase) ||
                                               string.Equals(e.DifficultyLevel, difficulty, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(language))
            {
                filtered = filtered.Where(e => string.Equals(e.LanguageCode, language, StringComparison.OrdinalIgnoreCase));
            }

            var list = filtered.ToList();

            algorithmService.QuickSort(list, new LeaderboardComparer());

            for (var i = 0; i < list.Count; i++)
            {
                list[i].Rank = i + 1;
            }

            if (page.HasValue && pageSize.HasValue)
            {
                var paged = PagedResult<UserLeaderboardEntry>.Create(list, page.Value, pageSize.Value);
                return Results.Ok(paged);
            }

            return Results.Ok(list);
        });

        group.MapGet("/reports/leaderboard.xlsx", async (
            [FromQuery] string? category,
            [FromQuery] string? difficulty,
            [FromQuery] string? language,
            ITypingResultRepository resultRepo,
            IExcelReportService excelReportService,
            IAlgorithmService algorithmService,
            CancellationToken ct) =>
        {
            await ExcelExportSemaphore.WaitAsync(ct);
            try
            {
                var all = await resultRepo.GetLeaderboardAsync(null, ct);
                var filtered = all.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(category))
                {
                    filtered = filtered.Where(e => string.Equals(e.ModeDisplayName, category, StringComparison.OrdinalIgnoreCase) ||
                                                   string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrWhiteSpace(difficulty))
                {
                    filtered = filtered.Where(e => string.Equals(e.DifficultyDisplayName, difficulty, StringComparison.OrdinalIgnoreCase) ||
                                                   string.Equals(e.DifficultyLevel, difficulty, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrWhiteSpace(language))
                {
                    filtered = filtered.Where(e => string.Equals(e.LanguageCode, language, StringComparison.OrdinalIgnoreCase));
                }

                var list = filtered.ToList();
                algorithmService.QuickSort(list, new LeaderboardComparer());

                for (var i = 0; i < list.Count; i++)
                {
                    list[i].Rank = i + 1;
                }

                var tempPath = Path.Combine(Path.GetTempPath(), $"Leaderboard_{Guid.NewGuid():N}.xlsx");

                await excelReportService.ExportLeaderboardToExcelAsync(list, tempPath);
                var bytes = await File.ReadAllBytesAsync(tempPath, ct);

                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                }

                return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Leaderboard.xlsx");
            }
            finally
            {
                ExcelExportSemaphore.Release();
            }
        });

        return app;
    }
}
