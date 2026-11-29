using TypingTrainer.Domain.Entities;

namespace TypingTrainer.DAL.Repositories;

public interface IDictionaryRepository
{
    Task<List<Dictionary>> GetActiveDictionariesAsync(string? languageCode = null, string? difficulty = null, string? category = null, CancellationToken cancellationToken = default);
    Task<Dictionary?> GetByIdAsync(int dictionaryId, CancellationToken cancellationToken = default);
    Task<int> AddDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default);
    Task<bool> UpdateDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default);
    Task<bool> DeleteDictionaryAsync(int dictionaryId, CancellationToken cancellationToken = default);
    Task<List<Dictionary>> GetAllDictionariesAdminAsync(CancellationToken cancellationToken = default);
    Task SetActiveStatusAsync(int dictionaryId, bool isActive, CancellationToken cancellationToken = default);
}
