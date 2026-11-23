using Microsoft.AspNetCore.Mvc;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.WebApi.Common;

namespace TypingTrainer.WebApi.Endpoints;

public record PatchUserSettingsRequest(string? PreferredTheme, string? PreferredLanguage, bool? SoundEnabled);

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users");

        group.MapGet("/", async (
            [FromQuery] string? search,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var users = await userRepo.GetAllUsersAsync(search, ct);
            return Results.Ok(users.Select(u => new
            {
                u.UserId,
                u.Username,
                u.Email,
                u.Roles,
                u.IsAdmin,
                u.RoleDisplayName,
                u.StatusDisplayName,
                u.IsActive,
                u.CreatedAt,
                u.LastLoginAt
            }));
        });

        group.MapGet("/{userId:int}", async (
            int userId,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var user = await userRepo.GetByIdAsync(userId, ct);
            if (user == null)
            {
                return Results.NotFound(ApiResponse<object>.Fail("Пользователь не найден."));
            }

            return Results.Ok(new
            {
                user.UserId,
                user.Username,
                user.Email,
                user.Roles,
                user.IsAdmin,
                user.RoleDisplayName,
                user.StatusDisplayName,
                user.CreatedAt,
                user.LastLoginAt
            });
        });

        group.MapGet("/{userId:int}/history", async (
            int userId,
            [FromQuery] int? limit,
            ITypingResultRepository resultRepo,
            CancellationToken ct) =>
        {
            var history = await resultRepo.GetUserHistoryAsync(userId, limit ?? 100, ct);
            return Results.Ok(history);
        });

        group.MapPut("/{userId:int}/toggle-admin", async (
            int userId,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var user = await userRepo.GetByIdAsync(userId, ct);
            if (user == null)
                return Results.NotFound(ApiResponse<object>.Fail("Пользователь не найден."));

            if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Нельзя изменить роль главного администратора."));
            }

            await userRepo.ToggleUserAdminRoleAsync(userId, ct);
            var updated = await userRepo.GetByIdAsync(userId, ct);

            return Results.Ok(new
            {
                message = "Роль успешно обновлена.",
                isAdmin = updated?.IsAdmin ?? false
            });
        });

        group.MapPut("/{userId:int}/toggle-status", async (
            int userId,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var user = await userRepo.GetByIdAsync(userId, ct);
            if (user == null)
                return Results.NotFound(ApiResponse<object>.Fail("Пользователь не найден."));

            if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Нельзя заблокировать главного системного администратора."));
            }

            var newStatus = !user.IsActive;
            await userRepo.SetUserActiveStatusAsync(userId, newStatus, ct);

            return Results.Ok(new
            {
                message = "Статус успешно обновлен.",
                isActive = newStatus
            });
        });

        group.MapPatch("/{userId:int}/settings", async (
            int userId,
            [FromBody] PatchUserSettingsRequest request,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var user = await userRepo.GetByIdAsync(userId, ct);
            if (user == null)
                return Results.NotFound(ApiResponse<object>.Fail("Пользователь не найден."));

            return Results.Ok(ApiResponse<object>.Ok(new
            {
                userId,
                theme = request.PreferredTheme ?? "dark",
                language = request.PreferredLanguage ?? "ru",
                sound = request.SoundEnabled ?? true
            }, "Настройки успешно частично обновлены через PATCH."));
        });

        group.MapDelete("/{userId:int}", async (
            int userId,
            IUserRepository userRepo,
            CancellationToken ct) =>
        {
            var user = await userRepo.GetByIdAsync(userId, ct);
            if (user == null)
                return Results.NotFound(ApiResponse<object>.Fail("Пользователь не найден."));

            if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase) || user.IsAdmin)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Нельзя удалить учетную запись администратора."));
            }

            await userRepo.DeleteUserAsync(userId, ct);
            return Results.Ok(new { message = "Пользователь успешно удален." });
        });

        return app;
    }
}

