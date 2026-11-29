using TypingTrainer.BLL.Services;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Enums;

namespace TypingTrainer.Tests;

[TestClass]
public class TypingSessionServiceTests
{
    private static TypingSessionService CreateService() => new(new MetricsCalculator());

    [TestMethod]
    public void InitializeSession_TextCategory_PreservesExactTextVerbatim()
    {
        var service = CreateService();
        var exactText = "Exact sentence with Punctuation, numbers 123, and Order!";
        var dict = new Dictionary
        {
            DictionaryId = 10,
            Title = "Verbatim Text",
            Category = "Text",
            LanguageCode = "en-US",
            DifficultyLevel = "Intermediate",
            TextContent = exactText,
            SymbolCount = exactText.Length
        };

        service.InitializeSession(dict);

        Assert.AreEqual(exactText.Length, service.TotalSymbols);
        var segments = service.GetTextSegments();
        var reconstructed = string.Concat(segments.Select(s => s.Text));
        Assert.AreEqual(exactText, reconstructed);
    }

    [TestMethod]
    public void InitializeSession_TextCategoryWithLineBreaks_NormalizesLineBreaksPreservingWords()
    {
        var service = CreateService();
        var dict = new Dictionary
        {
            DictionaryId = 11,
            Title = "Multiline Text",
            Category = "Text",
            LanguageCode = "ru-RU",
            DifficultyLevel = "Beginner",
            TextContent = "Первая строка.\r\nВторая строка.",
            SymbolCount = 29
        };

        service.InitializeSession(dict);

        var reconstructed = string.Concat(service.GetTextSegments().Select(s => s.Text));
        Assert.AreEqual("Первая строка. Вторая строка.", reconstructed);
    }

    [TestMethod]
    public void InitializeSession_TextCategoryWithConsecutiveLineBreaks_CollapsesToSingleSpace()
    {
        var service = CreateService();
        var dict = new Dictionary
        {
            DictionaryId = 15,
            Title = "Paragraph Breaks",
            Category = "Text",
            LanguageCode = "en-US",
            DifficultyLevel = "Intermediate",
            TextContent = "First paragraph.\r\n\r\nSecond paragraph.\n\nThird.",
            SymbolCount = 46
        };

        service.InitializeSession(dict);

        var reconstructed = string.Concat(service.GetTextSegments().Select(s => s.Text));
        Assert.AreEqual("First paragraph. Second paragraph. Third.", reconstructed);
    }

    [TestMethod]
    public void InitializeSession_WordsCategory_RandomizesFromWordPool()
    {
        var service = CreateService();
        var wordsPool = Enumerable.Range(1, 50).Select(i => $"word{i}").ToArray();
        var poolText = string.Join(" ", wordsPool);
        var dict = new Dictionary
        {
            DictionaryId = 12,
            Title = "Word Pool",
            Category = "Words",
            LanguageCode = "en-US",
            DifficultyLevel = "Beginner",
            TextContent = poolText,
            SymbolCount = poolText.Length
        };

        service.InitializeSession(dict);
        var firstRun = string.Concat(service.GetTextSegments().Select(s => s.Text));
        var firstTokens = firstRun.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        Assert.AreEqual(30, firstTokens.Length);
        Assert.IsTrue(firstTokens.All(t => wordsPool.Contains(t)));

        // Second initialization should draw a new randomized sequence
        service.InitializeSession(dict);
        var secondRun = string.Concat(service.GetTextSegments().Select(s => s.Text));
        Assert.AreNotEqual(firstRun, secondRun);
    }

    [TestMethod]
    public void InitializeSession_WordsCategoryWithSingleWord_RepeatsAvailableWordSafely()
    {
        var service = CreateService();
        var dict = new Dictionary
        {
            DictionaryId = 13,
            Title = "Single Word",
            Category = "Words",
            LanguageCode = "en-US",
            DifficultyLevel = "Advanced",
            TextContent = "alpha",
            SymbolCount = 5
        };

        service.InitializeSession(dict);
        var text = string.Concat(service.GetTextSegments().Select(s => s.Text));
        var tokens = text.Split(' ');

        Assert.AreEqual(30, tokens.Length);
        Assert.IsTrue(tokens.All(t => t == "alpha"));
    }

    [TestMethod]
    public void InitializeSession_EmptyWordsPool_ProducesZeroSymbols()
    {
        var service = CreateService();
        var dict = new Dictionary
        {
            DictionaryId = 14,
            Title = "Empty Pool",
            Category = "Words",
            LanguageCode = "ru-RU",
            DifficultyLevel = "Beginner",
            TextContent = "   \r\n\t  ",
            SymbolCount = 0
        };

        service.InitializeSession(dict);

        Assert.AreEqual(0, service.TotalSymbols);
        Assert.AreEqual(SessionState.NotStarted, service.State);
    }
}
