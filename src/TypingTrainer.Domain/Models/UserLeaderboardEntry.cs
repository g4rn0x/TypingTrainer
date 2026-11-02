namespace TypingTrainer.Domain.Models;

public class UserLeaderboardEntry
{
    public int DictionaryId { get; set; }
    public string DictionaryTitle { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public string DifficultyLevel { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public decimal BestNetWpm { get; set; }
    public decimal BestCpm { get; set; }
    public decimal BestAccuracy { get; set; }
    public int TotalSessionsCompleted { get; set; }
}

