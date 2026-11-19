using Microsoft.AspNetCore.Mvc;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public record TelemetrySubmissionRequest(long ResultId, List<KeystrokeTelemetry> Telemetry);

public static class SessionEndpoints
{
    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sessions").WithTags("TypingSessions");

        group.MapPost("/", async (
            [FromBody] TypingResult sessionResult,
            ITypingResultRepository resultRepo,
            CancellationToken ct) =>
        {
            if (sessionResult.DurationSeconds <= 0)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Длительность сессии должна быть больше 0 секунд."));
            }

            var newId = await resultRepo.SaveSessionResultAsync(sessionResult, ct);
            sessionResult.ResultId = newId;

            return Results.Created($"/api/sessions/{newId}", ApiResponse<object>.Ok(new
            {
                ResultId = newId,
                sessionResult.NetWpm,
                sessionResult.GrossWpm,
                sessionResult.Cpm,
                sessionResult.Accuracy,
                sessionResult.ErrorCount
            }, "Результат сессии успешно сохранен."));
        });

        group.MapPost("/telemetry", async (
            [FromBody] TelemetrySubmissionRequest request,
            ITelemetryQueue telemetryQueue,
            CancellationToken ct) =>
        {
            if (request.ResultId <= 0 || request.Telemetry == null || request.Telemetry.Count == 0)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Переданы некорректные данные телеметрии."));
            }

            await telemetryQueue.EnqueueAsync(new TelemetryBatch(request.ResultId, request.Telemetry), ct);
            return Results.Accepted(null, ApiResponse<object>.Ok(new { queued = true, count = request.Telemetry.Count }, "Телеметрия принята для фоновой обработки."));
        });

        return app;
    }
}
