using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Security;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Connection;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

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

var emailConfig = builder.Configuration.GetSection("EmailSettings");
builder.Services.AddSingleton<IEmailSender>(_ => new SmtpEmailSender(
    emailConfig.GetValue<string>("SmtpHost") ?? "smtp.mail.ru",
    emailConfig.GetValue<int>("SmtpPort", 465),
    emailConfig.GetValue<bool>("UseSsl", true),
    emailConfig.GetValue<string>("SenderEmail") ?? "",
    emailConfig.GetValue<string>("SenderDisplayName") ?? "TypingTrainer",
    emailConfig.GetValue<string>("AppPassword") ?? string.Empty
));

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var verificationCodes = new ConcurrentDictionary<string, (string Code, DateTime ExpiresAt)>();

app.MapPost("/api/auth/send-code", async (SendCodeRequest request, IUserRepository userRepo, IEmailSender emailSender) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Username))
    {
        return Results.BadRequest(new { message = "Email и логин не могут быть пустыми." });
    }

    var existingEmail = await userRepo.GetByEmailAsync(request.Email.Trim());
    if (existingEmail != null)
    {
        return Results.Conflict(new { message = "Пользователь с такой электронной почтой уже зарегистрирован." });
    }

    var existingUsername = await userRepo.GetByUsernameAsync(request.Username.Trim());
    if (existingUsername != null)
    {
        return Results.Conflict(new { message = "Пользователь с таким логином уже зарегистрирован." });
    }

    var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
    verificationCodes[request.Email.Trim().ToLowerInvariant()] = (code, DateTime.UtcNow.AddMinutes(5));

    await emailSender.SendVerificationCodeAsync(request.Email.Trim(), request.Username.Trim(), code);
    return Results.Ok(new { message = "Код подтверждения отправлен на почту.", expiresSeconds = 300 });
});

app.MapPost("/api/auth/verify-code", (VerifyCodeRequest request) =>
{
    var key = request.Email.Trim().ToLowerInvariant();
    if (!verificationCodes.TryGetValue(key, out var entry))
    {
        return Results.BadRequest(new { message = "Код подтверждения не запрашивался или устарел." });
    }

    if (DateTime.UtcNow > entry.ExpiresAt)
    {
        verificationCodes.TryRemove(key, out _);
        return Results.BadRequest(new { message = "Срок действия кода истек. Запросите новый код." });
    }

    if (!string.Equals(entry.Code, request.Code?.Trim(), StringComparison.Ordinal))
    {
        return Results.BadRequest(new { message = "Неверный проверочный код." });
    }

    verificationCodes.TryRemove(key, out _);
    return Results.Ok(new { message = "Код успешно подтвержден." });
});

app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService) =>
{
    var user = await authService.AuthenticateAsync(request.LoginOrEmail, request.Password);
    return Results.Ok(new
    {
        user.UserId,
        user.Username,
        user.Email,
        user.Roles,
        user.IsAdmin,
        user.RoleDisplayName,
        user.StatusDisplayName,
        user.CreatedAt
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
        user.Roles,
        user.IsAdmin,
        user.RoleDisplayName,
        user.StatusDisplayName,
        user.CreatedAt
    });
});

app.MapGet("/api/dictionaries", async ([FromQuery] string? language, [FromQuery] string? difficulty, [FromQuery] string? category, IDictionaryRepository dictRepo) =>
{
    var list = await dictRepo.GetActiveDictionariesAsync(language, difficulty, category);
    return Results.Ok(list);
});

app.MapGet("/api/dictionaries/admin", async (IDictionaryRepository dictRepo) =>
{
    var list = await dictRepo.GetAllDictionariesAdminAsync();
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

app.MapGet("/api/leaderboard", async (
    [FromQuery] string? category,
    [FromQuery] string? difficulty,
    [FromQuery] string? language,
    ITypingResultRepository resultRepo) =>
{
    var all = await resultRepo.GetLeaderboardAsync();
    var filtered = all.AsEnumerable();

    if (!string.IsNullOrWhiteSpace(category))
    {
        filtered = filtered.Where(e => string.Equals(e.ModeDisplayName, category, StringComparison.OrdinalIgnoreCase) || string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase));
    }
    if (!string.IsNullOrWhiteSpace(difficulty))
    {
        filtered = filtered.Where(e => string.Equals(e.DifficultyDisplayName, difficulty, StringComparison.OrdinalIgnoreCase) || string.Equals(e.DifficultyLevel, difficulty, StringComparison.OrdinalIgnoreCase));
    }
    if (!string.IsNullOrWhiteSpace(language))
    {
        filtered = filtered.Where(e => string.Equals(e.LanguageCode, language, StringComparison.OrdinalIgnoreCase));
    }

    var list = filtered.ToList();
    for (int i = 0; i < list.Count; i++)
    {
        list[i].Rank = i + 1;
    }

    return Results.Ok(list);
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

app.MapPost("/api/sessions", async (TypingResult sessionResult, ITypingResultRepository resultRepo) =>
{
    var newId = await resultRepo.SaveSessionResultAsync(sessionResult);
    return Results.Created($"/api/sessions/{newId}", new { ResultId = newId, sessionResult.NetWpm, sessionResult.Accuracy });
});

app.MapGet("/api/users/{userId:int}", async (int userId, IUserRepository userRepo) =>
{
    var user = await userRepo.GetByIdAsync(userId);
    if (user == null)
    {
        return Results.NotFound(new { message = "Пользователь не найден." });
    }
    return Results.Ok(new
    {
        user.UserId,
        user.Username,
        user.Email,
        user.Roles,
        user.IsAdmin,
        user.RoleDisplayName,
        user.StatusDisplayName,
        user.CreatedAt,
        user.LastLoginAt
    });
});

app.MapGet("/api/users", async (IUserRepository userRepo) =>
{
    var users = await userRepo.GetAllUsersAsync();
    return Results.Ok(users.Select(u => new
    {
        u.UserId,
        u.Username,
        u.Email,
        u.Roles,
        u.IsAdmin,
        u.RoleDisplayName,
        u.StatusDisplayName,
        u.IsActive,
        u.CreatedAt,
        u.LastLoginAt
    }));
});

app.MapPut("/api/users/{userId:int}/toggle-admin", async (int userId, IUserRepository userRepo) =>
{
    var user = await userRepo.GetByIdAsync(userId);
    if (user == null) return Results.NotFound(new { message = "Пользователь не найден." });
    if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { message = "Нельзя изменить роль главного администратора." });
    }

    await userRepo.ToggleUserAdminRoleAsync(userId);
    var updated = await userRepo.GetByIdAsync(userId);
    return Results.Ok(new { message = "Роль успешно обновлена.", isAdmin = updated?.IsAdmin ?? false });
});

app.MapPut("/api/users/{userId:int}/toggle-status", async (int userId, IUserRepository userRepo) =>
{
    var user = await userRepo.GetByIdAsync(userId);
    if (user == null) return Results.NotFound(new { message = "Пользователь не найден." });
    if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { message = "Нельзя заблокировать главного системного администратора." });
    }

    var newStatus = !user.IsActive;
    await userRepo.SetUserActiveStatusAsync(userId, newStatus);
    return Results.Ok(new { message = "Статус успешно обновлен.", isActive = newStatus });
});

app.MapDelete("/api/users/{userId:int}", async (int userId, IUserRepository userRepo) =>
{
    var user = await userRepo.GetByIdAsync(userId);
    if (user == null) return Results.NotFound(new { message = "Пользователь не найден." });
    if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { message = "Нельзя удалить главного администратора." });
    }

    await userRepo.DeleteUserAsync(userId);
    return Results.Ok(new { message = "Пользователь успешно удален." });
});

app.MapGet("/api/users/{userId:int}/history", async (int userId, [FromQuery] int? limit, ITypingResultRepository resultRepo) =>
{
    var history = await resultRepo.GetUserHistoryAsync(userId, limit ?? 100);
    return Results.Ok(history);
});

app.Run();

public record LoginRequest(string LoginOrEmail, string Password);
public record RegisterRequest(string Username, string Email, string Password);
public record SendCodeRequest(string Username, string Email);
public record VerifyCodeRequest(string Email, string Code);
