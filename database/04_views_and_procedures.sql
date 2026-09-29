-- ============================================================================
-- Скрипт 04: Хранимые процедуры и аналитические представления
-- База данных: TypingTrainerDb
-- ============================================================================

USE [TypingTrainerDb];
GO

-- 1. Представление: Лидерборд лучших результатов по словарям
IF OBJECT_ID(N'dbo.vw_UserLeaderboard', N'V') IS NOT NULL
    DROP VIEW dbo.vw_UserLeaderboard;
GO

CREATE VIEW dbo.vw_UserLeaderboard
AS
SELECT 
    d.DictionaryId,
    d.Title AS DictionaryTitle,
    d.LanguageCode,
    d.DifficultyLevel,
    u.UserId,
    u.Username,
    MAX(r.NetWpm) AS BestNetWpm,
    MAX(r.Cpm) AS BestCpm,
    MAX(r.Accuracy) AS BestAccuracy,
    COUNT(r.ResultId) AS TotalSessionsCompleted
FROM dbo.TypingResults r
INNER JOIN dbo.Users u ON r.UserId = u.UserId
INNER JOIN dbo.Dictionaries d ON r.DictionaryId = d.DictionaryId
GROUP BY d.DictionaryId, d.Title, d.LanguageCode, d.DifficultyLevel, u.UserId, u.Username;
GO

-- 2. Представление: Анализ матрицы частых ошибок пользователей
IF OBJECT_ID(N'dbo.vw_UserMistakeMatrix', N'V') IS NOT NULL
    DROP VIEW dbo.vw_UserMistakeMatrix;
GO

CREATE VIEW dbo.vw_UserMistakeMatrix
AS
SELECT 
    r.UserId,
    u.Username,
    t.ExpectedChar,
    t.ActualChar,
    COUNT(*) AS MistakeCount,
    AVG(t.DwellTimeMs) AS AvgDwellTimeMs,
    AVG(t.FlightTimeMs) AS AvgFlightTimeMs
FROM dbo.KeystrokeTelemetry t
INNER JOIN dbo.TypingResults r ON t.ResultId = r.ResultId
INNER JOIN dbo.Users u ON r.UserId = u.UserId
WHERE t.IsCorrect = 0
GROUP BY r.UserId, u.Username, t.ExpectedChar, t.ActualChar;
GO

-- 3. Хранимая процедура: Сохранение результатов сессии набора
IF OBJECT_ID(N'dbo.sp_SaveTypingSession', N'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_SaveTypingSession;
GO

CREATE PROCEDURE dbo.sp_SaveTypingSession
    @UserId          INT,
    @DictionaryId    INT,
    @GrossWpm        DECIMAL(6,2),
    @NetWpm          DECIMAL(6,2),
    @Cpm             DECIMAL(6,2),
    @Accuracy        DECIMAL(5,2),
    @ErrorCount      INT,
    @DurationSeconds DECIMAL(7,2),
    @NewResultId     BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    
    BEGIN TRANSACTION;
    
    INSERT INTO dbo.TypingResults (
        UserId,
        DictionaryId,
        GrossWpm,
        NetWpm,
        Cpm,
        Accuracy,
        ErrorCount,
        DurationSeconds,
        CreatedAt
    )
    VALUES (
        @UserId,
        @DictionaryId,
        @GrossWpm,
        @NetWpm,
        @Cpm,
        @Accuracy,
        @ErrorCount,
        @DurationSeconds,
        SYSDATETIME()
    );
    
    SET @NewResultId = SCOPE_IDENTITY();
    
    COMMIT TRANSACTION;
END;
GO

-- 4. Хранимая процедура: Получение динамики скорости пользователя
IF OBJECT_ID(N'dbo.sp_GetUserSpeedProgress', N'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GetUserSpeedProgress;
GO

CREATE PROCEDURE dbo.sp_GetUserSpeedProgress
    @UserId INT,
    @TopCount INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT TOP (@TopCount)
        r.ResultId,
        d.Title AS DictionaryTitle,
        d.DifficultyLevel,
        r.NetWpm,
        r.GrossWpm,
        r.Cpm,
        r.Accuracy,
        r.ErrorCount,
        r.DurationSeconds,
        r.CreatedAt
    FROM dbo.TypingResults r
    INNER JOIN dbo.Dictionaries d ON r.DictionaryId = d.DictionaryId
    WHERE r.UserId = @UserId
    ORDER BY r.CreatedAt DESC;
END;
GO

PRINT 'Представления и хранимые процедуры успешно созданы.';
GO
