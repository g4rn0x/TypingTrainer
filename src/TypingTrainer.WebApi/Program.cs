using System.Diagnostics;
using TypingTrainer.BLL.Security;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Connection;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.WebApi.BackgroundServices;
using TypingTrainer.WebApi.Endpoints;
using TypingTrainer.WebApi.Middlewares;
using TypingTrainer.WebApi.Services;

StartSqlService("MSSQL$SQLEXPRESS");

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

app.UseHttpsRedirection();

app.MapAuthEndpoints();
app.MapDictionaryEndpoints();
app.MapSessionEndpoints();
app.MapLeaderboardEndpoints();
app.MapUserEndpoints();
app.MapAnalyticsEndpoints();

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

app.Run();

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
