using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace TypingTrainer.BLL.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly string _host;
    private readonly int _port;
    private readonly bool _useSsl;
    private readonly string _senderEmail;
    private readonly string _senderDisplayName;
    private readonly string _appPassword;

    public SmtpEmailSender(string host, int port, bool useSsl, string senderEmail, string senderDisplayName, string appPassword)
    {
        _host = host;
        _port = port;
        _useSsl = useSsl;
        _senderEmail = senderEmail;
        _senderDisplayName = senderDisplayName;
        _appPassword = appPassword;
    }

    public async Task<bool> SendVerificationCodeAsync(string recipientEmail, string recipientUsername, string verificationCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_appPassword) || string.IsNullOrWhiteSpace(_senderEmail))
            return false;

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_senderDisplayName, _senderEmail));
            message.To.Add(new MailboxAddress(recipientUsername, recipientEmail));
            message.Subject = "Код подтверждения регистрации в TypingTrainer";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 500px; margin: 0 auto; padding: 24px; border: 1px solid #e0e0e0; border-radius: 12px; background-color: #fafafa;'>
                        <h2 style='color: #2b2b36; margin-top: 0;'>TypingTrainer</h2>
                        <p style='color: #4f5366; font-size: 15px;'>Здравствуйте, <b>{recipientUsername}</b>!</p>
                        <p style='color: #4f5366; font-size: 14px;'>Ваш код для подтверждения адреса электронной почты:</p>
                        <div style='text-align: center; margin: 24px 0;'>
                            <span style='display: inline-block; font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #d97706; background: #fff3d6; padding: 12px 28px; border-radius: 8px; border: 1px dashed #d97706;'>{verificationCode}</span>
                        </div>
                        <p style='color: #7f849c; font-size: 13px;'>Код действителен в течение 5 минут. Если вы не регистрировались в TypingTrainer, просто проигнорируйте это письмо.</p>
                        <hr style='border: none; border-top: 1px solid #e5e5e5; margin: 20px 0;'/>
                        <p style='color: #a0a4b8; font-size: 11px; text-align: center;'>TypingTrainer — система обучения скоростной печати</p>
                    </div>"
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            var secureSocketOptions = _useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;

            await client.ConnectAsync(_host, _port, secureSocketOptions, cancellationToken);
            await client.AuthenticateAsync(_senderEmail, _appPassword, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            return true;
        }
        catch
        {
            return false;
        }
    }
}

