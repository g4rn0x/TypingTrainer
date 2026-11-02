using System.IO;
using System.Text.Json;

namespace TypingTrainer.WPF.Common;

public class EmailSettings
{
    public string SmtpHost { get; set; } = "smtp.mail.ru";
    public int SmtpPort { get; set; } = 465;
    public bool UseSsl { get; set; } = true;
    public string SenderEmail { get; set; } = "";
    public string SenderDisplayName { get; set; } = "TypingTrainer";
    public string AppPassword { get; set; } = "";
}

public class AppConfig
{
    public string Server { get; set; } = @".\SQLEXPRESS";
    public string DatabaseName { get; set; } = "TypingTrainerDb";
    public bool UseWindowsAuth { get; set; } = true;
    public string UserId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = "http://localhost:5000";
    public EmailSettings EmailSettings { get; set; } = new();

    public string BuildConnectionString()
    {
        if (UseWindowsAuth)
        {
            return $"Server={Server};Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=15;";
        }

        return $"Server={Server};Database={DatabaseName};User Id={UserId};Password={Password};TrustServerCertificate=True;Connect Timeout=15;";
    }

    public static AppConfig Load()
    {
        const string fileName = "appsettings.json";
        if (File.Exists(fileName))
        {
            try
            {
                var json = File.ReadAllText(fileName);
                var config = JsonSerializer.Deserialize<AppConfig>(json);
                if (config != null) return config;
            }
            catch
            {
            }
        }

        var defaultConfig = new AppConfig();
        try
        {
            var json = JsonSerializer.Serialize(defaultConfig, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(fileName, json);
        }
        catch
        {
        }

        return defaultConfig;
    }
}
