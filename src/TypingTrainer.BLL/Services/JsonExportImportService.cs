using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.BLL.Services;

public class JsonExportImportService : IExportImportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
        PropertyNameCaseInsensitive = true
    };

    public async Task ExportDictionariesToJsonAsync(IEnumerable<Dictionary> dictionaries, string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var stream = File.Create(filePath);
            await JsonSerializer.SerializeAsync(stream, dictionaries, JsonOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new TypingTrainerException($"Ошибка при экспорте словарей в JSON: {ex.Message}", ex);
        }
    }

    public async Task<List<Dictionary>> ImportDictionariesFromJsonAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new ValidationException($"Файл '{filePath}' не найден.");

        try
        {
            await using var stream = File.OpenRead(filePath);
            var result = await JsonSerializer.DeserializeAsync<List<Dictionary>>(stream, JsonOptions, cancellationToken);
            return result ?? new List<Dictionary>();
        }
        catch (Exception ex)
        {
            throw new TypingTrainerException($"Ошибка при чтении или десериализации JSON: {ex.Message}", ex);
        }
    }
}

