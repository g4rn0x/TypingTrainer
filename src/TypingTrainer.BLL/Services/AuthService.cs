using TypingTrainer.BLL.Security;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.BLL.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<User> AuthenticateAsync(string loginOrEmail, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(loginOrEmail))
            throw new ValidationException("Логин или Email не могут быть пустыми.");

        if (string.IsNullOrWhiteSpace(password))
            throw new ValidationException("Пароль не может быть пустым.");

        var user = loginOrEmail.Contains('@')
            ? await _userRepository.GetByEmailAsync(loginOrEmail.Trim(), cancellationToken)
            : await _userRepository.GetByUsernameAsync(loginOrEmail.Trim(), cancellationToken);

        if (user == null)
            throw new AuthenticationException("Пользователь с указанными учетными данными не найден.");

        if (!user.IsActive)
            throw new AuthenticationException("Учетная запись заблокирована администратором.");

        var isValidPassword = _passwordHasher.VerifyPassword(password, user.PasswordHash, user.Salt);
        if (!isValidPassword)
            throw new AuthenticationException("Неверный пароль. Проверьте правильность ввода.");

        await _userRepository.UpdateLastLoginAsync(user.UserId, cancellationToken);
        return user;
    }

    public async Task<User> RegisterAsync(string username, string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
            throw new ValidationException("Имя пользователя должно содержать не менее 3 символов.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            throw new ValidationException("Укажите корректный адрес электронной почты.");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new ValidationException("Пароль должен содержать минимум 6 символов.");

        username = username.Trim();
        email = email.Trim().ToLowerInvariant();

        var existingByUsername = await _userRepository.GetByUsernameAsync(username, cancellationToken);
        if (existingByUsername != null)
            throw new ValidationException("Пользователь с таким именем уже зарегистрирован.");

        var existingByEmail = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (existingByEmail != null)
            throw new ValidationException("Пользователь с таким email уже зарегистрирован.");

        var (hash, salt) = _passwordHasher.HashPassword(password);

        var newUser = new User
        {
            Username = username,
            Email = email,
            PasswordHash = hash,
            Salt = salt,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createdId = await _userRepository.CreateUserWithRoleAndSettingsAsync(newUser, "User", cancellationToken);
        newUser.UserId = createdId;
        newUser.Roles.Add("User");

        return newUser;
    }

    public User CreateGuestSession()
    {
        var randomId = Random.Shared.Next(1000, 9999);
        return new User
        {
            UserId = 0,
            Username = $"guest_{randomId}",
            Email = $"guest_{randomId}@local",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Roles = new List<string> { "Guest" }
        };
    }
}
