namespace TypingTrainer.Domain.Entities;

public class Dictionary
{
    public int DictionaryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TextContent { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "ru-RU";
    public string DifficultyLevel { get; set; } = "Beginner";
    public string Category { get; set; } = "Words";
    public int SymbolCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
