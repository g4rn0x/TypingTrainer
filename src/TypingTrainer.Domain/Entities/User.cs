namespace TypingTrainer.Domain.Entities;

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public List<string> Roles { get; set; } = new();

    public bool IsAdmin => Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) || Roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase);
    public string RoleDisplayName => IsAdmin ? "Админ" : "Пользователь";
    public string StatusDisplayName => IsActive ? "Активен" : "Заблокирован";
    public string StatusActionDisplayName => IsActive ? "Блок" : "Разблок";
}
