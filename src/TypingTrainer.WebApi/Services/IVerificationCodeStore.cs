namespace TypingTrainer.WebApi.Services;

public interface IVerificationCodeStore
{
    void SaveCode(string email, string code, TimeSpan ttl);
    bool VerifyCode(string email, string code);
    int CleanupExpiredCodes();
}

