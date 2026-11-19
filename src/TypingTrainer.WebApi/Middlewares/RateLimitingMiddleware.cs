using System.Collections.Concurrent;
using System.Text.Json;
using TypingTrainer.WebApi.Common;

namespace TypingTrainer.WebApi.Middlewares;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ConcurrentDictionary<string, List<DateTime>> _requestLogs = new();
    private readonly int _maxRequestsPerMinute;

    public RateLimitingMiddleware(RequestDelegate next, int maxRequestsPerMinute = 180)
    {
        _next = next;
        _maxRequestsPerMinute = maxRequestsPerMinute;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown_client";
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

        var isAuthEndpoint = path.Contains("/api/auth/login") || path.Contains("/api/auth/send-code");
        var limit = isAuthEndpoint ? 10 : _maxRequestsPerMinute;

        var key = $"{ip}:{path}";
        var now = DateTime.UtcNow;

        var timestamps = _requestLogs.GetOrAdd(key, _ => new List<DateTime>());

        lock (timestamps)
        {
            timestamps.RemoveAll(t => (now - t).TotalSeconds > 60);

            if (timestamps.Count >= limit)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.Headers["Retry-After"] = "10";

                var payload = ApiResponse<object>.Fail("Поубавь свой пыл! Сервер не успевает за твоими пальцами. Подожди пару секунд.");
                var json = JsonSerializer.Serialize(payload);
                context.Response.WriteAsync(json);
                return;
            }

            timestamps.Add(now);
        }

        await _next(context);
    }
}

