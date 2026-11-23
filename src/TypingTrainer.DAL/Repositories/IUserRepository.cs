using TypingTrainer.Domain.Entities;

namespace TypingTrainer.DAL.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<int> CreateUserWithRoleAndSettingsAsync(User user, string roleName, CancellationToken cancellationToken = default);
    Task<List<User>> GetAllUsersAsync(string? search = null, CancellationToken cancellationToken = default);
    Task UpdateLastLoginAsync(int userId, CancellationToken cancellationToken = default);
    Task SetUserActiveStatusAsync(int userId, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteUserAsync(int userId, CancellationToken cancellationToken = default);
    Task ToggleUserAdminRoleAsync(int userId, CancellationToken cancellationToken = default);
}

