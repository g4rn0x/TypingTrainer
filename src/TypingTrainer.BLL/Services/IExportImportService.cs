using TypingTrainer.Domain.Entities;

namespace TypingTrainer.BLL.Services;

public interface IExportImportService
{
    Task ExportDictionariesToJsonAsync(IEnumerable<Dictionary> dictionaries, string filePath, CancellationToken cancellationToken = default);
    Task<List<Dictionary>> ImportDictionariesFromJsonAsync(string filePath, CancellationToken cancellationToken = default);
}

