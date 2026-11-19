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

    public async Task ExportDictionariesToJsonStreamAsync(IEnumerable<Dictionary> dictionaries, Stream outputStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dictionaries);
        ArgumentNullException.ThrowIfNull(outputStream);

        try
        {
            await JsonSerializer.SerializeAsync(outputStream, dictionaries, JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new TypingTrainerException($"Ошибка при сериализации словарей в JSON-поток: {ex.Message}", ex);
        }
    }

    public async Task<List<Dictionary>> ImportDictionariesFromJsonStreamAsync(Stream inputStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputStream);

        try
        {
            using var document = await JsonDocument.ParseAsync(inputStream, cancellationToken: cancellationToken);
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                return document.RootElement.Deserialize<List<Dictionary>>(JsonOptions) ?? new List<Dictionary>();
            }
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                var single = document.RootElement.Deserialize<Dictionary>(JsonOptions);
                return single != null ? new List<Dictionary> { single } : new List<Dictionary>();
            }

            return new List<Dictionary>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new TypingTrainerException($"Ошибка при чтении или десериализации JSON из потока: {ex.Message}", ex);
        }
    }

    public async Task ExportDictionariesToJsonAsync(IEnumerable<Dictionary> dictionaries, string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var stream = File.Create(filePath);
            await ExportDictionariesToJsonStreamAsync(dictionaries, stream, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not TypingTrainerException)
        {
            throw new TypingTrainerException($"Ошибка при экспорте словарей в файл '{filePath}': {ex.Message}", ex);
        }
    }

    public async Task<List<Dictionary>> ImportDictionariesFromJsonAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new ValidationException($"Файл '{filePath}' не найден.");

        try
        {
            await using var stream = File.OpenRead(filePath);
            return await ImportDictionariesFromJsonStreamAsync(stream, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not TypingTrainerException and not ValidationException)
        {
            throw new TypingTrainerException($"Ошибка при чтении JSON из файла '{filePath}': {ex.Message}", ex);
        }
    }
}
