using System.Collections.Concurrent;

namespace TypingTrainer.WebApi.Services;

public class VerificationCodeStore : IVerificationCodeStore
{
    private readonly ConcurrentDictionary<string, (string Code, DateTime ExpiresAt)> _codes = new(StringComparer.OrdinalIgnoreCase);

    public void SaveCode(string email, string code, TimeSpan ttl)
    {
        var expiresAt = DateTime.UtcNow.Add(ttl);
        _codes[email.Trim()] = (code.Trim(), expiresAt);
    }

    public bool VerifyCode(string email, string code)
    {
        var key = email.Trim();
        if (!_codes.TryGetValue(key, out var entry))
            return false;

        if (DateTime.UtcNow > entry.ExpiresAt)
        {
            _codes.TryRemove(key, out _);
            return false;
        }

        if (string.Equals(entry.Code, code?.Trim(), StringComparison.Ordinal))
        {
            _codes.TryRemove(key, out _);
            return true;
        }

        return false;
    }

    public int CleanupExpiredCodes()
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _codes
            .Where(kv => kv.Value.ExpiresAt < now)
            .Select(kv => kv.Key)
            .ToList();

        var removed = 0;
        foreach (var key in expiredKeys)
        {
            if (_codes.TryRemove(key, out _))
                removed++;
        }

        return removed;
    }
}

