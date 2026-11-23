using System.Data;
using Microsoft.Data.SqlClient;
using TypingTrainer.DAL.Connection;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.DAL.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT u.UserId, u.Username, u.Email, u.PasswordHash, u.Salt, u.IsActive, u.CreatedAt, u.LastLoginAt,
                   r.RoleName
            FROM dbo.Users u
            LEFT JOIN dbo.UserRoles ur ON u.UserId = ur.UserId
            LEFT JOIN dbo.Roles r ON ur.RoleId = r.RoleId
            WHERE u.UserId = @UserId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            User? user = null;

            while (await reader.ReadAsync(cancellationToken))
            {
                if (user == null)
                {
                    user = MapUserFromReader(reader);
                }

                if (!reader.IsDBNull(reader.GetOrdinal("RoleName")))
                {
                    var roleName = reader.GetString(reader.GetOrdinal("RoleName"));
                    if (!user.Roles.Contains(roleName))
                        user.Roles.Add(roleName);
                }
            }

            return user;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при получении пользователя по ID из базы данных.", ex);
        }
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT u.UserId, u.Username, u.Email, u.PasswordHash, u.Salt, u.IsActive, u.CreatedAt, u.LastLoginAt,
                   r.RoleName
            FROM dbo.Users u
            LEFT JOIN dbo.UserRoles ur ON u.UserId = ur.UserId
            LEFT JOIN dbo.Roles r ON ur.RoleId = r.RoleId
            WHERE u.Email = @Email;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 100) { Value = email });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            User? user = null;

            while (await reader.ReadAsync(cancellationToken))
            {
                if (user == null)
                {
                    user = MapUserFromReader(reader);
                }

                if (!reader.IsDBNull(reader.GetOrdinal("RoleName")))
                {
                    var roleName = reader.GetString(reader.GetOrdinal("RoleName"));
                    if (!user.Roles.Contains(roleName))
                        user.Roles.Add(roleName);
                }
            }

            return user;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при поиске пользователя по Email.", ex);
        }
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT u.UserId, u.Username, u.Email, u.PasswordHash, u.Salt, u.IsActive, u.CreatedAt, u.LastLoginAt,
                   r.RoleName
            FROM dbo.Users u
            LEFT JOIN dbo.UserRoles ur ON u.UserId = ur.UserId
            LEFT JOIN dbo.Roles r ON ur.RoleId = r.RoleId
            WHERE u.Username = @Username;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, 50) { Value = username });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            User? user = null;

            while (await reader.ReadAsync(cancellationToken))
            {
                if (user == null)
                {
                    user = MapUserFromReader(reader);
                }

                if (!reader.IsDBNull(reader.GetOrdinal("RoleName")))
                {
                    var roleName = reader.GetString(reader.GetOrdinal("RoleName"));
                    if (!user.Roles.Contains(roleName))
                        user.Roles.Add(roleName);
                }
            }

            return user;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при поиске пользователя по логину.", ex);
        }
    }

    public async Task<int> CreateUserWithRoleAndSettingsAsync(User user, string roleName, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        try
        {
            const string insertUserSql = @"
                INSERT INTO dbo.Users (Username, Email, PasswordHash, Salt, IsActive, CreatedAt)
                VALUES (@Username, @Email, @PasswordHash, @Salt, @IsActive, SYSDATETIME());
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int newUserId;
            await using (var cmdUser = new SqlCommand(insertUserSql, connection, transaction))
            {
                cmdUser.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, 50) { Value = user.Username });
                cmdUser.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 100) { Value = user.Email });
                cmdUser.Parameters.Add(new SqlParameter("@PasswordHash", SqlDbType.VarBinary, 64) { Value = user.PasswordHash });
                cmdUser.Parameters.Add(new SqlParameter("@Salt", SqlDbType.VarBinary, 16) { Value = user.Salt });
                cmdUser.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = user.IsActive });

                var result = await cmdUser.ExecuteScalarAsync(cancellationToken);
                newUserId = Convert.ToInt32(result);
            }

            const string assignRoleSql = @"
                INSERT INTO dbo.UserRoles (UserId, RoleId, AssignedAt)
                SELECT @UserId, RoleId, SYSDATETIME()
                FROM dbo.Roles
                WHERE RoleName = @RoleName;";

            await using (var cmdRole = new SqlCommand(assignRoleSql, connection, transaction))
            {
                cmdRole.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = newUserId });
                cmdRole.Parameters.Add(new SqlParameter("@RoleName", SqlDbType.NVarChar, 50) { Value = roleName });
                await cmdRole.ExecuteNonQueryAsync(cancellationToken);
            }

            const string insertSettingsSql = @"
                INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph, UpdatedAt)
                VALUES (@UserId, N'Dark', 24, 1, 1, 1, SYSDATETIME());";

            await using (var cmdSettings = new SqlCommand(insertSettingsSql, connection, transaction))
            {
                cmdSettings.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = newUserId });
                await cmdSettings.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            user.UserId = newUserId;
            return newUserId;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new DatabaseAccessException("Ошибка транзакции при регистрации нового пользователя.", ex);
        }
    }

    public async Task<List<User>> GetAllUsersAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT u.UserId, u.Username, u.Email, u.PasswordHash, u.Salt, u.IsActive, u.CreatedAt, u.LastLoginAt,
                   r.RoleName
            FROM dbo.Users u
            LEFT JOIN dbo.UserRoles ur ON u.UserId = ur.UserId
            LEFT JOIN dbo.Roles r ON ur.RoleId = r.RoleId";

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " WHERE u.Username LIKE @Search";
        }

        sql += " ORDER BY u.CreatedAt DESC;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            if (!string.IsNullOrWhiteSpace(search))
            {
                command.Parameters.Add(new SqlParameter("@Search", SqlDbType.NVarChar, 100) { Value = $"%{search.Trim()}%" });
            }

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var userMap = new Dictionary<int, User>();

            while (await reader.ReadAsync(cancellationToken))
            {
                var userId = reader.GetInt32(reader.GetOrdinal("UserId"));
                if (!userMap.TryGetValue(userId, out var user))
                {
                    user = MapUserFromReader(reader);
                    userMap[userId] = user;
                }

                if (!reader.IsDBNull(reader.GetOrdinal("RoleName")))
                {
                    var roleName = reader.GetString(reader.GetOrdinal("RoleName"));
                    if (!user.Roles.Contains(roleName))
                        user.Roles.Add(roleName);
                }
            }

            return userMap.Values.ToList();
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при выгрузке реестра пользователей.", ex);
        }
    }

    public async Task UpdateLastLoginAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.Users SET LastLoginAt = SYSDATETIME() WHERE UserId = @UserId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка обновления времени входа пользователя.", ex);
        }
    }

    public async Task SetUserActiveStatusAsync(int userId, bool isActive, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.Users SET IsActive = @IsActive WHERE UserId = @UserId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = isActive });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка обновления статуса активности пользователя.", ex);
        }
    }

    public async Task DeleteUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            IF EXISTS (
                SELECT 1 FROM dbo.Users u
                LEFT JOIN dbo.UserRoles ur ON u.UserId = ur.UserId
                WHERE u.UserId = @UserId AND (u.Username = 'admin' OR ur.RoleId = 1)
            )
            BEGIN
                RAISERROR(N'Удаление учетной записи администратора запрещено.', 16, 1);
                RETURN;
            END;

            DELETE FROM dbo.Users WHERE UserId = @UserId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при удалении пользователя из базы данных.", ex);
        }
    }

    public async Task ToggleUserAdminRoleAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string checkSql = "SELECT COUNT(1) FROM dbo.UserRoles WHERE UserId = @UserId AND RoleId = 1;";
        const string insertSql = "INSERT INTO dbo.UserRoles (UserId, RoleId) VALUES (@UserId, 1);";
        const string deleteSql = "DELETE FROM dbo.UserRoles WHERE UserId = @UserId AND RoleId = 1;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var checkCmd = new SqlCommand(checkSql, connection);
            checkCmd.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync(cancellationToken)) > 0;

            var toggleSql = exists ? deleteSql : insertSql;
            await using var toggleCmd = new SqlCommand(toggleSql, connection);
            toggleCmd.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            await toggleCmd.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при изменении прав администратора пользователя.", ex);
        }
    }

    private static User MapUserFromReader(SqlDataReader reader)
    {
        return new User
        {
            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
            Username = reader.GetString(reader.GetOrdinal("Username")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            PasswordHash = (byte[])reader["PasswordHash"],
            Salt = (byte[])reader["Salt"],
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            LastLoginAt = reader.IsDBNull(reader.GetOrdinal("LastLoginAt")) ? null : reader.GetDateTime(reader.GetOrdinal("LastLoginAt")),
            Roles = new List<string>()
        };
    }
}
