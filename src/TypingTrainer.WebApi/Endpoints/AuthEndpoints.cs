using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public record LoginRequest(string LoginOrEmail, string Password);
public record RegisterRequest(string Username, string Email, string Password);
public record SendCodeRequest(string Username, string Email);
public record VerifyCodeRequest(string Email, string Code);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/send-code", async (
            [FromBody] SendCodeRequest request,
            IUserRepository userRepo,
            IEmailSender emailSender,
            IVerificationCodeStore codeStore,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Username))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Email и логин не могут быть пустыми."));
            }

            var existingEmail = await userRepo.GetByEmailAsync(request.Email.Trim(), ct);
            if (existingEmail != null)
            {
                return Results.Conflict(ApiResponse<object>.Fail("Пользователь с такой электронной почтой уже зарегистрирован."));
            }

            var existingUsername = await userRepo.GetByUsernameAsync(request.Username.Trim(), ct);
            if (existingUsername != null)
            {
                return Results.Conflict(ApiResponse<object>.Fail("Пользователь с таким логином уже зарегистрирован."));
            }

            var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            codeStore.SaveCode(request.Email, code, TimeSpan.FromMinutes(5));

            await emailSender.SendVerificationCodeAsync(request.Email.Trim(), request.Username.Trim(), code);
            return Results.Ok(ApiResponse<object>.Ok(new { expiresSeconds = 300 }, "Код подтверждения отправлен на почту."));
        });

        group.MapPost("/verify-code", (
            [FromBody] VerifyCodeRequest request,
            IVerificationCodeStore codeStore) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Code))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Email и код обязательны для заполнения."));
            }

            var isValid = codeStore.VerifyCode(request.Email, request.Code);
            if (!isValid)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Неверный или просроченный проверочный код."));
            }

            return Results.Ok(ApiResponse<object>.Ok(new { verified = true }, "Код успешно подтвержден."));
        });

        group.MapPost("/login", async (
            [FromBody] LoginRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var user = await authService.AuthenticateAsync(request.LoginOrEmail, request.Password, ct);
            return Results.Ok(ApiResponse<object>.Ok(new
            {
                user.UserId,
                user.Username,
                user.Email,
                user.Roles,
                user.IsAdmin,
                user.RoleDisplayName,
                user.StatusDisplayName,
                user.CreatedAt
            }, "Вход выполнен успешно."));
        });

        group.MapPost("/register", async (
            [FromBody] RegisterRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var user = await authService.RegisterAsync(request.Username, request.Email, request.Password, ct);
            return Results.Created($"/api/users/{user.UserId}", ApiResponse<object>.Ok(new
            {
                user.UserId,
                user.Username,
                user.Email,
                user.Roles,
                user.IsAdmin,
                user.RoleDisplayName,
                user.StatusDisplayName,
                user.CreatedAt
            }, "Регистрация успешно завершена."));
        });

        group.MapPost("/guest", (IAuthService authService) =>
        {
            var guest = authService.CreateGuestSession();
            return Results.Ok(ApiResponse<object>.Ok(new
            {
                guest.UserId,
                guest.Username,
                guest.Email,
                guest.Roles,
                guest.IsAdmin,
                RoleDisplayName = "Гость",
                StatusDisplayName = "Активен"
            }, "Гостевая сессия создана."));
        });

        return app;
    }
}

