using TypingTrainer.Domain.Entities;

namespace TypingTrainer.BLL.Services;

public interface IAuthService
{
    Task<User> AuthenticateAsync(string loginOrEmail, string password, CancellationToken cancellationToken = default);
    Task<User> RegisterAsync(string username, string email, string password, CancellationToken cancellationToken = default);
    User CreateGuestSession();
}

