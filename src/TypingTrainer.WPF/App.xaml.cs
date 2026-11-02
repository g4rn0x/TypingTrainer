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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);

        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var config = AppConfig.Load();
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
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
