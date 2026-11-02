namespace TypingTrainer.Domain.Entities;

public class UserSettings
{
    public int SettingId { get; set; }
    public int UserId { get; set; }
    public string Theme { get; set; } = "Dark";
    public int FontSize { get; set; } = 24;
    public bool SoundEnabled { get; set; } = true;
    public bool ShowHands { get; set; } = true;
    public bool ShowSpeedGraph { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

