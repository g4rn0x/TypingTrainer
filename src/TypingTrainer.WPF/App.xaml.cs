using System.Diagnostics;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TypingTrainer.BLL.Security;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Connection;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.WPF.Common;
using TypingTrainer.WPF.ViewModels;

namespace TypingTrainer.WPF;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private string _sqlServiceName = "MSSQL$SQLEXPRESS";

    protected override void OnStartup(StartupEventArgs e)
    {
        var config = AppConfig.Load();
        _sqlServiceName = GetSqlServiceName(config.Server);

        StartSqlService(_sqlServiceName);

        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services, config);

        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services, AppConfig config)
    {
        var connectionString = config.BuildConnectionString();

        services.AddSingleton(config);
        services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDictionaryRepository, DictionaryRepository>();
        services.AddScoped<ITypingResultRepository, TypingResultRepository>();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<IMetricsCalculator, MetricsCalculator>();
        services.AddTransient<ITypingSessionService, TypingSessionService>();
        services.AddSingleton<IExportImportService, JsonExportImportService>();
        services.AddSingleton<IExcelReportService, ExcelReportService>();
        services.AddSingleton<IEmailSender>(_ => new SmtpEmailSender(
            config.EmailSettings.SmtpHost,
            config.EmailSettings.SmtpPort,
            config.EmailSettings.UseSsl,
            config.EmailSettings.SenderEmail,
            config.EmailSettings.SenderDisplayName,
            config.EmailSettings.AppPassword
        ));

        services.AddSingleton<LoginViewModel>();
        services.AddSingleton<TypingViewModel>();
        services.AddSingleton<LeaderboardViewModel>();
        services.AddSingleton<HistoryViewModel>();
        services.AddSingleton<ProfileViewModel>();
        services.AddSingleton<AdminViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _serviceProvider?.Dispose();
        }
        catch
        {
        }

        StopSqlService(_sqlServiceName);

        base.OnExit(e);
    }

    private static string GetSqlServiceName(string server)
    {
        if (string.IsNullOrWhiteSpace(server))
            return "MSSQL$SQLEXPRESS";

        var parts = server.Split('\\');
        if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
            return $"MSSQL${parts[1].Trim()}";

        return "MSSQLSERVER";
    }

    private static void StartSqlService(string serviceName)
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

    private static void StopSqlService(string serviceName)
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
}
