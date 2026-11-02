namespace TypingTrainer.BLL.Services;

public interface IEmailSender
{
    Task<bool> SendVerificationCodeAsync(string recipientEmail, string recipientUsername, string verificationCode, CancellationToken cancellationToken = default);
}

