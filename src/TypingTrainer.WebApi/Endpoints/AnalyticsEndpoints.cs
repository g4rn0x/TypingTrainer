using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public record TextComparisonRequest(string TargetText, string TypedText);
public record SlidingWindowRequest(List<KeystrokeTelemetry> Telemetry, int WindowSeconds = 5);

public static class AnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/analytics").WithTags("Analytics");

        group.MapPost("/compare-text", (
            [FromBody] TextComparisonRequest request,
            IAlgorithmService algorithmService) =>
        {
            if (string.IsNullOrEmpty(request.TargetText))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Целевой текст не может быть пустым."));
            }

            if (request.TargetText.Length > 10000 || (request.TypedText?.Length ?? 0) > 10000)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Длина текста превышает допустимый предел (10 000 символов)."));
            }

            var result = algorithmService.CompareTexts(request.TargetText, request.TypedText ?? string.Empty);
            return Results.Ok(ApiResponse<TextComparisonResult>.Ok(result, "Анализ расхождения текста выполнен успешно."));
        });

        group.MapPost("/sliding-window", (
            [FromBody] SlidingWindowRequest request,
            IAlgorithmService algorithmService) =>
        {
            if (request.Telemetry == null || request.Telemetry.Count == 0)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Телеметрия не может быть пустой."));
            }

            var points = algorithmService.CalculateSlidingWindow(request.Telemetry, Math.Clamp(request.WindowSeconds, 1, 30));
            return Results.Ok(ApiResponse<IReadOnlyList<SlidingWindowPoint>>.Ok(points, "Анализ скользящего окна выполнен успешно."));
        });

        group.MapGet("/speed-distribution", async (
            ITypingResultRepository resultRepo,
            CancellationToken ct) =>
        {
            var leaderboard = await resultRepo.GetLeaderboardAsync(null, ct);
            var wpmValues = leaderboard
                .Select(e => e.BestNetWpm)
                .Where(w => w > 0)
                .OrderBy(w => w)
                .ToList();

            if (wpmValues.Count == 0)
            {
                return Results.Ok(ApiResponse<object>.Ok(new
                {
                    totalSessions = 0,
                    mean = 0.0,
                    median = 0.0,
                    p90 = 0.0,
                    p95 = 0.0,
                    distribution = Array.Empty<object>()
                }));
            }

            var total = wpmValues.Count;
            var mean = Math.Round(wpmValues.Average(), 1);

            decimal median = total % 2 == 1
                ? wpmValues[total / 2]
                : Math.Round((wpmValues[(total / 2) - 1] + wpmValues[total / 2]) / 2.0m, 1);

            var p90Index = (int)Math.Ceiling(total * 0.90) - 1;
            var p95Index = (int)Math.Ceiling(total * 0.95) - 1;

            var p90 = wpmValues[Math.Clamp(p90Index, 0, total - 1)];
            var p95 = wpmValues[Math.Clamp(p95Index, 0, total - 1)];

            var distribution = wpmValues
                .GroupBy(w => (int)(w / 10) * 10)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    range = $"{g.Key}-{g.Key + 9} WPM",
                    count = g.Count()
                })
                .ToList();

            return Results.Ok(ApiResponse<object>.Ok(new
            {
                totalSessions = total,
                mean,
                median,
                p90,
                p95,
                distribution
            }, "Статистическое распределение скорости рассчитано."));
        });

        return app;
    }
}
