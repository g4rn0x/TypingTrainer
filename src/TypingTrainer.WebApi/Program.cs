using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Security;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Connection;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? @"Server=.\SQLEXPRESS;Database=TypingTrainerDb;Trusted_Connection=True;TrustServerCertificate=True;";

builder.Services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory(connectionString));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDictionaryRepository, DictionaryRepository>();
builder.Services.AddScoped<ITypingResultRepository, TypingResultRepository>();

builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IMetricsCalculator, MetricsCalculator>();
builder.Services.AddSingleton<IExcelReportService, ExcelReportService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService) =>
{
    var user = await authService.AuthenticateAsync(request.LoginOrEmail, request.Password);
    return Results.Ok(new
    {
        user.UserId,
        user.Username,
        user.Email,
        user.Roles,
        user.IsAdmin
    });
});

app.MapPost("/api/auth/register", async (RegisterRequest request, IAuthService authService) =>
{
    var user = await authService.RegisterAsync(request.Username, request.Email, request.Password);
    return Results.Created($"/api/users/{user.UserId}", new
    {
        user.UserId,
        user.Username,
        user.Email,
        user.Roles
    });
});

app.MapGet("/api/dictionaries", async ([FromQuery] string? language, [FromQuery] string? difficulty, [FromQuery] string? category, IDictionaryRepository dictRepo) =>
{
    var list = await dictRepo.GetActiveDictionariesAsync(language, difficulty, category);
    return Results.Ok(list);
});

app.MapGet("/api/dictionaries/{id:int}", async (int id, IDictionaryRepository dictRepo) =>
{
    var dict = await dictRepo.GetByIdAsync(id);
    return dict is not null ? Results.Ok(dict) : Results.NotFound(new { message = $"Словарь с ID {id} не найден." });
});

app.MapPost("/api/dictionaries", async (Dictionary dictionary, IDictionaryRepository dictRepo) =>
{
    var newId = await dictRepo.AddDictionaryAsync(dictionary);
    return Results.Created($"/api/dictionaries/{newId}", dictionary);
});

app.MapGet("/api/leaderboard", async ([FromQuery] int? dictionaryId, ITypingResultRepository resultRepo) =>
{
    var leaderboard = await resultRepo.GetLeaderboardAsync(dictionaryId);
    return Results.Ok(leaderboard);
});

app.MapPost("/api/sessions", async (TypingResult sessionResult, ITypingResultRepository resultRepo) =>
{
    var newId = await resultRepo.SaveSessionResultAsync(sessionResult);
    return Results.Created($"/api/sessions/{newId}", new { ResultId = newId, sessionResult.NetWpm, sessionResult.Accuracy });
});

app.MapGet("/api/users/{userId:int}/history", async (int userId, [FromQuery] int? limit, ITypingResultRepository resultRepo) =>
{
    var history = await resultRepo.GetUserHistoryAsync(userId, limit ?? 30);
    return Results.Ok(history);
});

app.MapGet("/api/reports/leaderboard.xlsx", async (ITypingResultRepository resultRepo, IExcelReportService excelReportService) =>
{
    var entries = await resultRepo.GetLeaderboardAsync();
    var tempPath = Path.Combine(Path.GetTempPath(), $"Leaderboard_{Guid.NewGuid():N}.xlsx");
    await excelReportService.ExportLeaderboardToExcelAsync(entries, tempPath);
    var bytes = await File.ReadAllBytesAsync(tempPath);
    File.Delete(tempPath);

    return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Leaderboard.xlsx");
});

app.Run();

public record LoginRequest(string LoginOrEmail, string Password);
public record RegisterRequest(string Username, string Email, string Password);
