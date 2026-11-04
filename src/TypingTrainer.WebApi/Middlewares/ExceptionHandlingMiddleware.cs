using System.Net;
using System.Text.Json;
using TypingTrainer.Domain.Exceptions;
using TypingTrainer.WebApi.Common;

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
            _logger.LogError(ex, "Исключение при обработке запроса: {Method} {Path}", context.Request.Method, context.Request.Path);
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
            UnauthorizedAccessException uex => (HttpStatusCode.Forbidden, uex.Message),
            InvalidOperationException iex => (HttpStatusCode.Conflict, iex.Message),
            DatabaseAccessException dex => (HttpStatusCode.InternalServerError, dex.Message),
            _ => (HttpStatusCode.InternalServerError, "Внутренняя ошибка сервера при обработке запроса.")
        };

        context.Response.StatusCode = (int)statusCode;

        var response = ApiResponse<object>.Fail(message);
        var json = JsonSerializer.Serialize(response);

        return context.Response.WriteAsync(json);
    }
}
