namespace TypingTrainer.Domain.Models;

public class UserLeaderboardEntry
{
    public int Rank { get; set; }
    public string RankDisplay => $"{Rank}";
    public int DictionaryId { get; set; }
    public string DictionaryTitle { get; set; } = string.Empty;
    public string Category { get; set; } = "Words";
    public string LanguageCode { get; set; } = string.Empty;
    public string DifficultyLevel { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public decimal BestNetWpm { get; set; }
    public decimal BestCpm { get; set; }
    public decimal BestAccuracy { get; set; }
    public int TotalSessionsCompleted { get; set; }

    public string ModeDisplayName => Category == "Text" ? "Текст" : "Слова";

    public string DifficultyDisplayName => DifficultyLevel switch
    {
        "Beginner" => "Начинающий",
        "Intermediate" => "Средний",
        "Advanced" => "Профессионал",
        _ => DifficultyLevel
    };

    public string RankColorHex => Rank switch
    {
        1 => "#F9E2AF",
        2 => "#BAC2DE",
        3 => "#EF9F76",
        _ => "#CDD6F4"
    };

    public string RankBackgroundHex => Rank switch
    {
        1 => "#35F9E2AF",
        2 => "#25BAC2DE",
        3 => "#25EF9F76",
        _ => "#00000000"
    };
}
