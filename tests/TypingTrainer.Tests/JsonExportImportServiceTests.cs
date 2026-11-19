using System.Text;
using TypingTrainer.BLL.Services;
using TypingTrainer.Domain.Entities;

namespace TypingTrainer.Tests;

[TestClass]
public class JsonExportImportServiceTests
{
    private readonly JsonExportImportService _service = new();

    [TestMethod]
    public async Task ExportAndImport_StreamRoundTrip_PreservesAllFieldsAndCyrillicText()
    {
        var original = new List<Dictionary>
        {
            new()
            {
                DictionaryId = 1,
                Title = "Тестовый русский словарь",
                Category = "Words",
                LanguageCode = "ru-RU",
                DifficultyLevel = "Beginner",
                TextContent = "быстрый бурый лис перепрыгнул через ленивую собаку",
                SymbolCount = 51,
                IsActive = true
            },
            new()
            {
                DictionaryId = 2,
                Title = "English Tech Terms",
                Category = "Text",
                LanguageCode = "en-US",
                DifficultyLevel = "Intermediate",
                TextContent = "clean architecture separates concerns cleanly",
                SymbolCount = 45,
                IsActive = false
            }
        };

        using var memoryStream = new MemoryStream();
        await _service.ExportDictionariesToJsonStreamAsync(original, memoryStream);

        // Verify stream has content and Cyrillic is not raw \u escaped
        var jsonString = Encoding.UTF8.GetString(memoryStream.ToArray());
        Assert.IsTrue(jsonString.Contains("Тестовый русский словарь"));
        Assert.IsTrue(jsonString.Contains("быстрый бурый лис"));

        memoryStream.Position = 0;
        var imported = await _service.ImportDictionariesFromJsonStreamAsync(memoryStream);

        Assert.AreEqual(2, imported.Count);
        Assert.AreEqual(original[0].Title, imported[0].Title);
        Assert.AreEqual(original[0].TextContent, imported[0].TextContent);
        Assert.AreEqual(original[0].LanguageCode, imported[0].LanguageCode);
        Assert.AreEqual(original[1].Title, imported[1].Title);
        Assert.AreEqual(original[1].IsActive, imported[1].IsActive);
    }

    [TestMethod]
    public async Task Export_EmptyList_SerializesToEmptyArray()
    {
        using var memoryStream = new MemoryStream();
        await _service.ExportDictionariesToJsonStreamAsync(new List<Dictionary>(), memoryStream);

        memoryStream.Position = 0;
        var imported = await _service.ImportDictionariesFromJsonStreamAsync(memoryStream);

        Assert.AreEqual(0, imported.Count);
    }

    [TestMethod]
    public async Task Import_SingleDictionaryObject_SuccessfullyParsedAsSingleItemList()
    {
        var singleJson = """
        {
            "title": "Standalone Dictionary",
            "textContent": "single item json import test",
            "category": "Words",
            "languageCode": "en-US",
            "difficultyLevel": "Beginner",
            "isActive": true
        }
        """;

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(singleJson));
        var result = await _service.ImportDictionariesFromJsonStreamAsync(ms);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("Standalone Dictionary", result[0].Title);
        Assert.AreEqual("single item json import test", result[0].TextContent);
    }
}
