using ClosedXML.Excel;
using TypingTrainer.Domain.Exceptions;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public class ExcelReportService : IExcelReportService
{
    public Task ExportLeaderboardToExcelStreamAsync(IEnumerable<UserLeaderboardEntry> leaderboard, Stream outputStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(leaderboard);
        ArgumentNullException.ThrowIfNull(outputStream);

        return Task.Run(() =>
        {
            try
            {
                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Таблица лидеров");

                worksheet.Cell(1, 1).Value = "СВОДНЫЙ ОТЧЁТ: ТАБЛИЦА ЛИДЕРОВ КЛАВИАТУРНОГО ТРЕНАЖЁРА";
                worksheet.Range(1, 1, 1, 10).Merge();
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 14;
                worksheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(43, 76, 126);
                worksheet.Cell(1, 1).Style.Font.FontColor = XLColor.White;

                worksheet.Cell(2, 1).Value = $"Дата выгрузки: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
                worksheet.Range(2, 1, 2, 10).Merge();
                worksheet.Cell(2, 1).Style.Font.Italic = true;
                worksheet.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                string[] headers =
                {
                    "№",
                    "Пользователь",
                    "Режим",
                    "Сложность",
                    "Словарь",
                    "Язык",
                    "Чистая скорость (WPM)",
                    "Знаков/мин (CPM)",
                    "Точность (%)",
                    "Пройдено тестов"
                };

                for (int col = 0; col < headers.Length; col++)
                {
                    var cell = worksheet.Cell(4, col + 1);
                    cell.Value = headers[col];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromArgb(230, 235, 245);
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                }

                int row = 5;
                int rank = 1;

                foreach (var entry in leaderboard)
                {
                    worksheet.Cell(row, 1).Value = rank++;
                    worksheet.Cell(row, 2).Value = entry.Username;
                    worksheet.Cell(row, 3).Value = entry.ModeDisplayName;
                    worksheet.Cell(row, 4).Value = entry.DifficultyDisplayName;
                    worksheet.Cell(row, 5).Value = entry.DictionaryTitle;
                    worksheet.Cell(row, 6).Value = entry.LanguageCode;
                    worksheet.Cell(row, 7).Value = entry.BestNetWpm;
                    worksheet.Cell(row, 8).Value = entry.BestCpm;
                    worksheet.Cell(row, 9).Value = entry.BestAccuracy;
                    worksheet.Cell(row, 10).Value = entry.TotalSessionsCompleted;

                    for (int c = 1; c <= 10; c++)
                    {
                        worksheet.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 7).Style.NumberFormat.Format = "0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "0.00";
                    worksheet.Cell(row, 9).Style.NumberFormat.Format = "0.00\\%";

                    row++;
                }

                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(outputStream);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new TypingTrainerException($"Ошибка при сохранении отчёта в Excel: {ex.Message}", ex);
            }
        }, cancellationToken);
    }

    public async Task ExportLeaderboardToExcelAsync(IEnumerable<UserLeaderboardEntry> leaderboard, string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var stream = File.Create(filePath);
            await ExportLeaderboardToExcelStreamAsync(leaderboard, stream, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not TypingTrainerException)
        {
            throw new TypingTrainerException($"Ошибка при сохранении отчёта в файл Excel '{filePath}': {ex.Message}", ex);
        }
    }
}
