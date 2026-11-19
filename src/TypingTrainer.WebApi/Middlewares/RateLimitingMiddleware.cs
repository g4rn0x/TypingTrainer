using System.Collections.Concurrent;
using System.Text.Json;
using TypingTrainer.WebApi.Common;

namespace TypingTrainer.WebApi.Middlewares;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ConcurrentDictionary<string, List<DateTime>> _requestLogs = new();
    private readonly int _maxRequestsPerMinute;
    private DateTime _lastCleanupUtc = DateTime.UtcNow;

    public RateLimitingMiddleware(RequestDelegate next, int maxRequestsPerMinute = 180)
    {
        _next = next;
        _maxRequestsPerMinute = maxRequestsPerMinute;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

        // Only rate limit API requests; static assets must never be throttled
        if (!path.StartsWith("/api"))
        {
            await _next(context);
            return;
        }

        var xForwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        var ip = !string.IsNullOrWhiteSpace(xForwardedFor)
            ? xForwardedFor.Split(',')[0].Trim()
            : context.Connection.RemoteIpAddress?.ToString() ?? "unknown_client";

        var isAuthEndpoint = path.Contains("/api/auth/login") || path.Contains("/api/auth/send-code");
        var limit = isAuthEndpoint ? 10 : _maxRequestsPerMinute;

        var key = $"{ip}:{path}";
        var now = DateTime.UtcNow;

        var timestamps = _requestLogs.GetOrAdd(key, _ => new List<DateTime>());
        bool isThrottled = false;

        lock (timestamps)
        {
            timestamps.RemoveAll(t => (now - t).TotalSeconds > 60);

            if (timestamps.Count >= limit)
            {
                isThrottled = true;
            }
            else
            {
                timestamps.Add(now);
            }
        }

        if (isThrottled)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers["Retry-After"] = "10";

            var payload = ApiResponse<object>.Fail("Поубавь свой пыл! Сервер не успевает за твоими пальцами. Подожди пару секунд.");
            var json = JsonSerializer.Serialize(payload);
            await context.Response.WriteAsync(json, context.RequestAborted);
            return;
        }

        // Periodic pruning of stale keys every 2 minutes
        if ((now - _lastCleanupUtc).TotalSeconds > 120)
        {
            _lastCleanupUtc = now;
            PruneStaleLogs(now);
        }

        await _next(context);
    }

    private void PruneStaleLogs(DateTime now)
    {
        foreach (var (k, list) in _requestLogs)
        {
            lock (list)
            {
                list.RemoveAll(t => (now - t).TotalSeconds > 60);
                if (list.Count == 0)
                {
                    _requestLogs.TryRemove(k, out _);
                }
            }
        }
    }
}
