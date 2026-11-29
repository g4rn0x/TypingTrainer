using System.Data;
using Microsoft.Data.SqlClient;
using TypingTrainer.DAL.Connection;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.DAL.Repositories;

public class DictionaryRepository : IDictionaryRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DictionaryRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Dictionary>> GetActiveDictionariesAsync(string? languageCode = null, string? difficulty = null, string? category = null, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT DictionaryId, Title, TextContent, LanguageCode, DifficultyLevel, Category, SymbolCount, IsActive, CreatedAt
            FROM dbo.Dictionaries
            WHERE IsActive = 1";

        if (!string.IsNullOrEmpty(languageCode))
            sql += " AND LanguageCode = @LanguageCode";

        if (!string.IsNullOrEmpty(difficulty))
            sql += " AND DifficultyLevel = @DifficultyLevel";

        if (!string.IsNullOrEmpty(category))
            sql += " AND Category = @Category";

        sql += " ORDER BY DictionaryId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            if (!string.IsNullOrEmpty(languageCode))
                command.Parameters.Add(new SqlParameter("@LanguageCode", SqlDbType.NVarChar, 10) { Value = languageCode });

            if (!string.IsNullOrEmpty(difficulty))
                command.Parameters.Add(new SqlParameter("@DifficultyLevel", SqlDbType.NVarChar, 20) { Value = difficulty });

            if (!string.IsNullOrEmpty(category))
                command.Parameters.Add(new SqlParameter("@Category", SqlDbType.NVarChar, 20) { Value = category });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var list = new List<Dictionary>();

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(MapDictionary(reader));
            }

            return list;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при получении списка активных словарей.", ex);
        }
    }

    public async Task<Dictionary?> GetByIdAsync(int dictionaryId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DictionaryId, Title, TextContent, LanguageCode, DifficultyLevel, Category, SymbolCount, IsActive, CreatedAt
            FROM dbo.Dictionaries
            WHERE DictionaryId = @DictionaryId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionaryId });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return MapDictionary(reader);
            }

            return null;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при получении словаря по ID.", ex);
        }
    }

    public async Task<int> AddDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO dbo.Dictionaries (Title, TextContent, LanguageCode, DifficultyLevel, Category, SymbolCount, IsActive, CreatedAt)
            VALUES (@Title, @TextContent, @LanguageCode, @DifficultyLevel, @Category, @SymbolCount, @IsActive, SYSDATETIME());
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            command.Parameters.Add(new SqlParameter("@Title", SqlDbType.NVarChar, 100) { Value = dictionary.Title });
            command.Parameters.Add(new SqlParameter("@TextContent", SqlDbType.NVarChar, -1) { Value = dictionary.TextContent });
            command.Parameters.Add(new SqlParameter("@LanguageCode", SqlDbType.NVarChar, 10) { Value = dictionary.LanguageCode });
            command.Parameters.Add(new SqlParameter("@DifficultyLevel", SqlDbType.NVarChar, 20) { Value = dictionary.DifficultyLevel });
            command.Parameters.Add(new SqlParameter("@Category", SqlDbType.NVarChar, 20) { Value = dictionary.Category ?? "Words" });
            command.Parameters.Add(new SqlParameter("@SymbolCount", SqlDbType.Int) { Value = dictionary.TextContent.Length });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = dictionary.IsActive });

            var result = await command.ExecuteScalarAsync(cancellationToken);
            var id = Convert.ToInt32(result);
            dictionary.DictionaryId = id;
            return id;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при добавлении нового словаря в базу данных.", ex);
        }
    }

    public async Task<bool> UpdateDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.Dictionaries
            SET Title = @Title,
                TextContent = @TextContent,
                LanguageCode = @LanguageCode,
                DifficultyLevel = @DifficultyLevel,
                Category = @Category,
                SymbolCount = @SymbolCount,
                IsActive = @IsActive
            WHERE DictionaryId = @DictionaryId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            command.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionary.DictionaryId });
            command.Parameters.Add(new SqlParameter("@Title", SqlDbType.NVarChar, 100) { Value = dictionary.Title });
            command.Parameters.Add(new SqlParameter("@TextContent", SqlDbType.NVarChar, -1) { Value = dictionary.TextContent });
            command.Parameters.Add(new SqlParameter("@LanguageCode", SqlDbType.NVarChar, 10) { Value = dictionary.LanguageCode });
            command.Parameters.Add(new SqlParameter("@DifficultyLevel", SqlDbType.NVarChar, 20) { Value = dictionary.DifficultyLevel });
            command.Parameters.Add(new SqlParameter("@Category", SqlDbType.NVarChar, 20) { Value = dictionary.Category ?? "Words" });
            command.Parameters.Add(new SqlParameter("@SymbolCount", SqlDbType.Int) { Value = dictionary.TextContent.Length });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = dictionary.IsActive });

            var rows = await command.ExecuteNonQueryAsync(cancellationToken);
            dictionary.SymbolCount = dictionary.TextContent.Length;
            return rows > 0;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при обновлении словаря в базе данных.", ex);
        }
    }

    public async Task<bool> DeleteDictionaryAsync(int dictionaryId, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

            try
            {
                const string deleteResultsSql = "DELETE FROM dbo.TypingResults WHERE DictionaryId = @DictionaryId;";
                await using (var cmdResults = new SqlCommand(deleteResultsSql, connection, transaction))
                {
                    cmdResults.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionaryId });
                    await cmdResults.ExecuteNonQueryAsync(cancellationToken);
                }

                const string deleteDictSql = "DELETE FROM dbo.Dictionaries WHERE DictionaryId = @DictionaryId;";
                int rows;
                await using (var cmdDict = new SqlCommand(deleteDictSql, connection, transaction))
                {
                    cmdDict.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionaryId });
                    rows = await cmdDict.ExecuteNonQueryAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
                return rows > 0;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при удалении словаря из базы данных.", ex);
        }
    }

    public async Task<List<Dictionary>> GetAllDictionariesAdminAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DictionaryId, Title, TextContent, LanguageCode, DifficultyLevel, Category, SymbolCount, IsActive, CreatedAt
            FROM dbo.Dictionaries
            ORDER BY DictionaryId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var list = new List<Dictionary>();
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(MapDictionary(reader));
            }

            return list;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при получении полного каталога словарей администратора.", ex);
        }
    }

    public async Task SetActiveStatusAsync(int dictionaryId, bool isActive, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.Dictionaries SET IsActive = @IsActive WHERE DictionaryId = @DictionaryId;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionaryId });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = isActive });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка обновления статуса активности словаря.", ex);
        }
    }

    private static Dictionary MapDictionary(SqlDataReader reader)
    {
        return new Dictionary
        {
            DictionaryId = reader.GetInt32(reader.GetOrdinal("DictionaryId")),
            Title = reader.GetString(reader.GetOrdinal("Title")),
            TextContent = reader.GetString(reader.GetOrdinal("TextContent")),
            LanguageCode = reader.GetString(reader.GetOrdinal("LanguageCode")),
            DifficultyLevel = reader.GetString(reader.GetOrdinal("DifficultyLevel")),
            Category = reader.IsDBNull(reader.GetOrdinal("Category")) ? "Words" : reader.GetString(reader.GetOrdinal("Category")),
            SymbolCount = reader.GetInt32(reader.GetOrdinal("SymbolCount")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
        };
    }
}
