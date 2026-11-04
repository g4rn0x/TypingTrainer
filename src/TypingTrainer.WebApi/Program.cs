using System.Diagnostics;
using TypingTrainer.BLL.Security;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Connection;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.WebApi.BackgroundServices;
using TypingTrainer.WebApi.Endpoints;
using TypingTrainer.WebApi.Middlewares;
using TypingTrainer.WebApi.Services;

var currentProcess = Process.GetCurrentProcess();
var existingProcesses = Process.GetProcessesByName(currentProcess.ProcessName)
    .Where(p => p.Id != currentProcess.Id)
    .ToList();

foreach (var p in existingProcesses)
{
    try
    {
        p.Kill();
        p.WaitForExit(3000);
    }
    catch
    {
    }
}

StartSqlService("MSSQL$SQLEXPRESS");

var baseDir = AppDomain.CurrentDomain.BaseDirectory;
var wwwRootDir = Path.Combine(baseDir, "wwwroot");
if (!Directory.Exists(wwwRootDir))
{
    var devWwwRoot = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\wwwroot"));
    if (Directory.Exists(devWwwRoot))
    {
        wwwRootDir = devWwwRoot;
    }
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = baseDir,
    WebRootPath = wwwRootDir
});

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

builder.Services.AddSingleton<IAlgorithmService, AlgorithmService>();
builder.Services.AddSingleton<ITelemetryQueue, TelemetryChannelQueue>();
builder.Services.AddSingleton<IVerificationCodeStore, VerificationCodeStore>();

builder.Services.AddHostedService<TelemetryBackgroundWorker>();
builder.Services.AddHostedService<ExpiredCodesCleanupWorker>();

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
app.UseMiddleware<RateLimitingMiddleware>();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapAuthEndpoints();
app.MapDictionaryEndpoints();
app.MapSessionEndpoints();
app.MapLeaderboardEndpoints();
app.MapUserEndpoints();
app.MapAnalyticsEndpoints();

app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { success = false, message = "Эндпоинт API не найден." });
        return;
    }
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "index.html"));
});

app.Lifetime.ApplicationStarted.Register(() =>
{
    try
    {
        var address = app.Urls.FirstOrDefault() ?? "http://localhost:5000";
        Process.Start(new ProcessStartInfo
        {
            FileName = address,
            UseShellExecute = true
        });
    }
    catch
    {
    }
});

app.Lifetime.ApplicationStopping.Register(() =>
{
    StopSqlService("MSSQL$SQLEXPRESS");
});

try
{
    app.Run();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"\n[КРИТИЧЕСКАЯ ОШИБКА]: {ex.Message}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"[ДЕТАЛИ]: {ex.InnerException.Message}");
    }
    Console.ResetColor();
    Console.WriteLine("\nНажмите любую клавишу для выхода...");
    try
    {
        Console.ReadKey();
    }
    catch
    {
    }
}

static void StartSqlService(string serviceName)
{
    try
    {
        var psi = new ProcessStartInfo
        {
            FileName = "net.exe",
            Arguments = $"start \"{serviceName}\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var process = Process.Start(psi);
        process?.WaitForExit(20000);
    }
    catch
    {
    }
}

static void StopSqlService(string serviceName)
{
    try
    {
        var psi = new ProcessStartInfo
        {
            FileName = "net.exe",
            Arguments = $"stop \"{serviceName}\" /y",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var process = Process.Start(psi);
        process?.WaitForExit(15000);
    }
    catch
    {
    }
}
