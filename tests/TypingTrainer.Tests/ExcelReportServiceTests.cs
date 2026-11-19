using ClosedXML.Excel;
using TypingTrainer.BLL.Services;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.Tests;

[TestClass]
public class ExcelReportServiceTests
{
    private readonly ExcelReportService _service = new();

    [TestMethod]
    public async Task ExportLeaderboardToExcelStreamAsync_ValidLeaderboard_GeneratesReadableExcelWorkbook()
    {
        var leaderboard = new List<UserLeaderboardEntry>
        {
            new()
            {
                Rank = 1,
                UserId = 1,
                Username = "speed_demon",
                DictionaryTitle = "Tech Terms",
                Category = "Words",
                DifficultyLevel = "Beginner",
                LanguageCode = "ru-RU",
                BestNetWpm = 112.5m,
                BestCpm = 562.5m,
                BestAccuracy = 98.4m,
                TotalSessionsCompleted = 42
            },
            new()
            {
                Rank = 2,
                UserId = 2,
                Username = "keyboard_ninja",
                DictionaryTitle = "Classic Prose",
                Category = "Text",
                DifficultyLevel = "Intermediate",
                LanguageCode = "en-US",
                BestNetWpm = 95.0m,
                BestCpm = 475.0m,
                BestAccuracy = 99.1m,
                TotalSessionsCompleted = 28
            }
        };

        using var ms = new MemoryStream();
        await _service.ExportLeaderboardToExcelStreamAsync(leaderboard, ms);

        Assert.IsTrue(ms.Length > 0, "Excel stream should contain data.");

        ms.Position = 0;
        using var workbook = new XLWorkbook(ms);
        var worksheet = workbook.Worksheet("Таблица лидеров");
        Assert.IsNotNull(worksheet);

        // Verify title and date rows
        Assert.IsTrue(worksheet.Cell(1, 1).GetString().Contains("СВОДНЫЙ ОТЧЁТ"));

        // Row 5: first entry
        Assert.AreEqual("1", worksheet.Cell(5, 1).GetString());
        Assert.AreEqual("speed_demon", worksheet.Cell(5, 2).GetString());
        Assert.AreEqual("Слова", worksheet.Cell(5, 3).GetString());
        Assert.AreEqual(112.5, worksheet.Cell(5, 7).GetDouble(), 0.01);

        // Row 6: second entry
        Assert.AreEqual("2", worksheet.Cell(6, 1).GetString());
        Assert.AreEqual("keyboard_ninja", worksheet.Cell(6, 2).GetString());
        Assert.AreEqual(95.0, worksheet.Cell(6, 7).GetDouble(), 0.01);
    }

    [TestMethod]
    public async Task ExportLeaderboardToExcelStreamAsync_EmptyLeaderboard_GeneratesHeaderOnlyWorkbook()
    {
        var empty = new List<UserLeaderboardEntry>();
        using var ms = new MemoryStream();

        await _service.ExportLeaderboardToExcelStreamAsync(empty, ms);

        Assert.IsTrue(ms.Length > 0);

        ms.Position = 0;
        using var workbook = new XLWorkbook(ms);
        var worksheet = workbook.Worksheet("Таблица лидеров");
        Assert.IsNotNull(worksheet);

        // Cell(4, 1) has the header "№"
        Assert.AreEqual("№", worksheet.Cell(4, 1).GetString());
        // Cell(5, 1) should be empty since there are 0 data rows
        Assert.IsTrue(worksheet.Cell(5, 1).IsEmpty());
    }

    [TestMethod]
    public async Task ExportLeaderboardToExcelStreamAsync_NullArguments_ThrowsArgumentNullException()
    {
        using var ms = new MemoryStream();
        bool caughtFirst = false;
        try
        {
            await _service.ExportLeaderboardToExcelStreamAsync(null!, ms);
        }
        catch (ArgumentNullException)
        {
            caughtFirst = true;
        }

        bool caughtSecond = false;
        try
        {
            await _service.ExportLeaderboardToExcelStreamAsync(new List<UserLeaderboardEntry>(), null!);
        }
        catch (ArgumentNullException)
        {
            caughtSecond = true;
        }

        Assert.IsTrue(caughtFirst);
        Assert.IsTrue(caughtSecond);
    }
}
