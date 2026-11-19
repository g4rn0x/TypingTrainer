using TypingTrainer.Domain.Entities;

namespace TypingTrainer.BLL.Services;

public interface IExportImportService
{
    Task ExportDictionariesToJsonStreamAsync(IEnumerable<Dictionary> dictionaries, Stream outputStream, CancellationToken cancellationToken = default);
    Task<List<Dictionary>> ImportDictionariesFromJsonStreamAsync(Stream inputStream, CancellationToken cancellationToken = default);
    Task ExportDictionariesToJsonAsync(IEnumerable<Dictionary> dictionaries, string filePath, CancellationToken cancellationToken = default);
    Task<List<Dictionary>> ImportDictionariesFromJsonAsync(string filePath, CancellationToken cancellationToken = default);
}
