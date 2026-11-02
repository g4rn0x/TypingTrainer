using System.Net;
using System.Text.Json;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.WebApi.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Необработанное исключение при обработке запроса: {Path}", context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var (statusCode, message) = exception switch
        {
            ValidationException vex => (HttpStatusCode.BadRequest, vex.Message),
            AuthenticationException aex => (HttpStatusCode.Unauthorized, aex.Message),
            EntityNotFoundException nex => (HttpStatusCode.NotFound, nex.Message),
            DatabaseAccessException dex => (HttpStatusCode.InternalServerError, dex.Message),
            _ => (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера.")
        };

        context.Response.StatusCode = (int)statusCode;

        var responsePayload = new
        {
            statusCode = (int)statusCode,
            error = statusCode.ToString(),
            message,
            timestamp = DateTime.UtcNow
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(responsePayload));
    }
}

