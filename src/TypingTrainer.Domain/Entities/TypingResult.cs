namespace TypingTrainer.Domain.Entities;

public class TypingResult
{
    public long ResultId { get; set; }
    public int UserId { get; set; }
    public int DictionaryId { get; set; }
    public decimal GrossWpm { get; set; }
    public decimal NetWpm { get; set; }
    public decimal Cpm { get; set; }
    public decimal Accuracy { get; set; }
    public int ErrorCount { get; set; }
    public decimal DurationSeconds { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? Username { get; set; }
    public string? DictionaryTitle { get; set; }
    public string Category { get; set; } = "Words";
    public string LanguageCode { get; set; } = "ru-RU";
    public string DifficultyLevel { get; set; } = "Beginner";

    public string ModeDisplayName => Category == "Text" ? "Текст" : "Слова";

    public string DifficultyDisplayName => DifficultyLevel switch
    {
        "Beginner" => "Начинающий",
        "Intermediate" => "Средний",
        "Advanced" => "Профессионал",
        _ => DifficultyLevel
    };
}
