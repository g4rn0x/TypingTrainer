using System.Data;
using Microsoft.Data.SqlClient;
using TypingTrainer.DAL.Connection;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;
using TypingTrainer.Domain.Exceptions;

namespace TypingTrainer.DAL.Repositories;

public class TypingResultRepository : ITypingResultRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public TypingResultRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> SaveSessionResultAsync(TypingResult result, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand("dbo.sp_SaveTypingSession", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = result.UserId });
            command.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = result.DictionaryId });
            command.Parameters.Add(new SqlParameter("@GrossWpm", SqlDbType.Decimal) { Precision = 6, Scale = 2, Value = result.GrossWpm });
            command.Parameters.Add(new SqlParameter("@NetWpm", SqlDbType.Decimal) { Precision = 6, Scale = 2, Value = result.NetWpm });
            command.Parameters.Add(new SqlParameter("@Cpm", SqlDbType.Decimal) { Precision = 6, Scale = 2, Value = result.Cpm });
            command.Parameters.Add(new SqlParameter("@Accuracy", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = result.Accuracy });
            command.Parameters.Add(new SqlParameter("@ErrorCount", SqlDbType.Int) { Value = result.ErrorCount });
            command.Parameters.Add(new SqlParameter("@DurationSeconds", SqlDbType.Decimal) { Precision = 7, Scale = 2, Value = result.DurationSeconds });

            var outputParam = new SqlParameter("@NewResultId", SqlDbType.BigInt)
            {
                Direction = ParameterDirection.Output
            };
            command.Parameters.Add(outputParam);

            await command.ExecuteNonQueryAsync(cancellationToken);
            var newId = Convert.ToInt64(outputParam.Value);
            result.ResultId = newId;
            return newId;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при сохранении результатов теста в процедуре sp_SaveTypingSession.", ex);
        }
    }

    public async Task SaveKeystrokeTelemetryBulkAsync(long resultId, IEnumerable<KeystrokeTelemetry> telemetryItems, CancellationToken cancellationToken = default)
    {
        var items = telemetryItems.ToList();
        if (items.Count == 0) return;

        var table = new DataTable("KeystrokeTelemetry");
        table.Columns.Add("ResultId", typeof(long));
        table.Columns.Add("CharIndex", typeof(int));
        table.Columns.Add("ExpectedChar", typeof(string));
        table.Columns.Add("ActualChar", typeof(string));
        table.Columns.Add("IsCorrect", typeof(bool));
        table.Columns.Add("DwellTimeMs", typeof(int));
        table.Columns.Add("FlightTimeMs", typeof(int));
        table.Columns.Add("KeyCode", typeof(int));
        table.Columns.Add("TimestampOffsetMs", typeof(int));

        foreach (var item in items)
        {
            table.Rows.Add(
                resultId,
                item.CharIndex,
                item.ExpectedChar,
                item.ActualChar,
                item.IsCorrect,
                item.DwellTimeMs,
                item.FlightTimeMs,
                item.KeyCode,
                item.TimestampOffsetMs
            );
        }

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "dbo.KeystrokeTelemetry",
                BatchSize = 1000,
                BulkCopyTimeout = 30
            };

            bulkCopy.ColumnMappings.Add("ResultId", "ResultId");
            bulkCopy.ColumnMappings.Add("CharIndex", "CharIndex");
            bulkCopy.ColumnMappings.Add("ExpectedChar", "ExpectedChar");
            bulkCopy.ColumnMappings.Add("ActualChar", "ActualChar");
            bulkCopy.ColumnMappings.Add("IsCorrect", "IsCorrect");
            bulkCopy.ColumnMappings.Add("DwellTimeMs", "DwellTimeMs");
            bulkCopy.ColumnMappings.Add("FlightTimeMs", "FlightTimeMs");
            bulkCopy.ColumnMappings.Add("KeyCode", "KeyCode");
            bulkCopy.ColumnMappings.Add("TimestampOffsetMs", "TimestampOffsetMs");

            await bulkCopy.WriteToServerAsync(table, cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка высокоскоростной пакетной вставки телеметрии через SqlBulkCopy.", ex);
        }
    }

    public async Task<List<UserLeaderboardEntry>> GetLeaderboardAsync(int? dictionaryId = null, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT DictionaryId, DictionaryTitle, Category, LanguageCode, DifficultyLevel, UserId, Username,
                   BestNetWpm, BestCpm, BestAccuracy, TotalSessionsCompleted
            FROM dbo.vw_UserLeaderboard";

        if (dictionaryId.HasValue)
            sql += " WHERE DictionaryId = @DictionaryId";

        sql += " ORDER BY BestNetWpm DESC, BestAccuracy DESC;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            if (dictionaryId.HasValue)
                command.Parameters.Add(new SqlParameter("@DictionaryId", SqlDbType.Int) { Value = dictionaryId.Value });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var list = new List<UserLeaderboardEntry>();

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(new UserLeaderboardEntry
                {
                    DictionaryId = reader.GetInt32(reader.GetOrdinal("DictionaryId")),
                    DictionaryTitle = reader.GetString(reader.GetOrdinal("DictionaryTitle")),
                    Category = reader.GetString(reader.GetOrdinal("Category")),
                    LanguageCode = reader.GetString(reader.GetOrdinal("LanguageCode")),
                    DifficultyLevel = reader.GetString(reader.GetOrdinal("DifficultyLevel")),
                    UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                    Username = reader.GetString(reader.GetOrdinal("Username")),
                    BestNetWpm = reader.GetDecimal(reader.GetOrdinal("BestNetWpm")),
                    BestCpm = reader.GetDecimal(reader.GetOrdinal("BestCpm")),
                    BestAccuracy = reader.GetDecimal(reader.GetOrdinal("BestAccuracy")),
                    TotalSessionsCompleted = reader.GetInt32(reader.GetOrdinal("TotalSessionsCompleted"))
                });
            }

            return list;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при обращении к аналитическому представлению vw_UserLeaderboard.", ex);
        }
    }

    public async Task<List<TypingResult>> GetUserHistoryAsync(int userId, int limit = 30, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand("dbo.sp_GetUserSpeedProgress", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            command.Parameters.Add(new SqlParameter("@TopCount", SqlDbType.Int) { Value = limit });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var list = new List<TypingResult>();

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(new TypingResult
                {
                    ResultId = reader.GetInt64(reader.GetOrdinal("ResultId")),
                    UserId = userId,
                    DictionaryTitle = reader.GetString(reader.GetOrdinal("DictionaryTitle")),
                    Category = reader.GetString(reader.GetOrdinal("Category")),
                    LanguageCode = reader.GetString(reader.GetOrdinal("LanguageCode")),
                    DifficultyLevel = reader.GetString(reader.GetOrdinal("DifficultyLevel")),
                    NetWpm = reader.GetDecimal(reader.GetOrdinal("NetWpm")),
                    GrossWpm = reader.GetDecimal(reader.GetOrdinal("GrossWpm")),
                    Cpm = reader.GetDecimal(reader.GetOrdinal("Cpm")),
                    Accuracy = reader.GetDecimal(reader.GetOrdinal("Accuracy")),
                    ErrorCount = reader.GetInt32(reader.GetOrdinal("ErrorCount")),
                    DurationSeconds = reader.GetDecimal(reader.GetOrdinal("DurationSeconds")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                });
            }

            return list;
        }
        catch (SqlException ex)
        {
            throw new DatabaseAccessException("Ошибка при вызове хранимой процедуры sp_GetUserSpeedProgress.", ex);
        }
    }
}
