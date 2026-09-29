-- ============================================================================
-- ПОЛНЫЙ СКРИПТ РАЗВЕРТЫВАНИЯ БАЗЫ ДАННЫХ TypingTrainerDb
-- Курсовой проект по дисциплине «Системы управления базами данных»
-- Тема: «Автоматизированная информационная система расчёта скорости набора текста»
-- Автор: Колесник В. А., группа 420604
--
-- Инструкция по выполнению:
-- 1. Откройте данный файл в SQL Server Management Studio (SSMS)
-- 2. Подключитесь к вашему серверу (например, .\SQLEXPRESS)
-- 3. Нажмите F5 (Выполнить / Execute)
-- ============================================================================

USE [master];
GO

-- 1. СОЗДАНИЕ БАЗЫ ДАННЫХ
IF EXISTS (SELECT name FROM sys.databases WHERE name = N'TypingTrainerDb')
BEGIN
    ALTER DATABASE [TypingTrainerDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [TypingTrainerDb];
    PRINT 'Существующая база данных TypingTrainerDb удалена.';
END
GO

CREATE DATABASE [TypingTrainerDb]
COLLATE Cyrillic_General_CI_AS;
GO

ALTER DATABASE [TypingTrainerDb] SET RECOVERY SIMPLE;
ALTER DATABASE [TypingTrainerDb] SET AUTO_UPDATE_STATISTICS ON;
ALTER DATABASE [TypingTrainerDb] SET READ_COMMITTED_SNAPSHOT ON;
GO

USE [TypingTrainerDb];
GO

-- 2. СОЗДАНИЕ ТАБЛИЦ И СВЯЗЕЙ

-- 2.1 Таблица системных ролей
CREATE TABLE dbo.Roles (
    RoleId          INT IDENTITY(1,1) NOT NULL,
    RoleName        NVARCHAR(50)      NOT NULL,
    Description     NVARCHAR(255)     NULL,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

-- 2.2 Таблица пользователей
CREATE TABLE dbo.Users (
    UserId          INT IDENTITY(1,1) NOT NULL,
    Username        NVARCHAR(50)      NOT NULL,
    Email           NVARCHAR(100)     NOT NULL,
    PasswordHash    VARBINARY(64)     NOT NULL,
    Salt            VARBINARY(16)     NOT NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
    LastLoginAt     DATETIME2(0)      NULL,
    
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Username_Length CHECK (LEN(Username) >= 3),
    CONSTRAINT CK_Users_Email_Format CHECK (Email LIKE N'%_@__%.__%')
);
GO

-- 2.3 Связующая таблица ролей пользователей (M:N)
CREATE TABLE dbo.UserRoles (
    UserId          INT          NOT NULL,
    RoleId          INT          NOT NULL,
    AssignedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_UserRoles PRIMARY KEY CLUSTERED (UserId, RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
        ON DELETE CASCADE
        ON UPDATE CASCADE,
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles (RoleId)
        ON DELETE CASCADE
        ON UPDATE CASCADE
);
GO

-- 2.4 Настройки пользователя (1:1)
CREATE TABLE dbo.UserSettings (
    SettingId       INT IDENTITY(1,1) NOT NULL,
    UserId          INT               NOT NULL,
    Theme           NVARCHAR(30)      NOT NULL CONSTRAINT DF_UserSettings_Theme DEFAULT N'Dark',
    FontSize        INT               NOT NULL CONSTRAINT DF_UserSettings_FontSize DEFAULT 24,
    SoundEnabled    BIT               NOT NULL CONSTRAINT DF_UserSettings_SoundEnabled DEFAULT 1,
    ShowHands       BIT               NOT NULL CONSTRAINT DF_UserSettings_ShowHands DEFAULT 1,
    ShowSpeedGraph  BIT               NOT NULL CONSTRAINT DF_UserSettings_ShowSpeedGraph DEFAULT 1,
    UpdatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_UserSettings_UpdatedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_UserSettings PRIMARY KEY CLUSTERED (SettingId),
    CONSTRAINT UQ_UserSettings_UserId UNIQUE (UserId),
    CONSTRAINT FK_UserSettings_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
        ON DELETE CASCADE
        ON UPDATE CASCADE,
    CONSTRAINT CK_UserSettings_FontSize CHECK (FontSize BETWEEN 14 AND 48),
    CONSTRAINT CK_UserSettings_Theme CHECK (Theme IN (N'Dark', N'Light', N'Matrix', N'Nord'))
);
GO

-- 2.5 Каталог тренировочных текстов
CREATE TABLE dbo.Dictionaries (
    DictionaryId    INT IDENTITY(1,1) NOT NULL,
    Title           NVARCHAR(100)     NOT NULL,
    TextContent     NVARCHAR(MAX)     NOT NULL,
    LanguageCode    NVARCHAR(10)      NOT NULL,
    DifficultyLevel NVARCHAR(20)      NOT NULL,
    SymbolCount     INT               NOT NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_Dictionaries_IsActive DEFAULT 1,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Dictionaries_CreatedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_Dictionaries PRIMARY KEY CLUSTERED (DictionaryId),
    CONSTRAINT CK_Dictionaries_Language CHECK (LanguageCode IN (N'ru-RU', N'en-US')),
    CONSTRAINT CK_Dictionaries_Difficulty CHECK (DifficultyLevel IN (N'Beginner', N'Intermediate', N'Advanced')),
    CONSTRAINT CK_Dictionaries_SymbolCount CHECK (SymbolCount > 0)
);
GO

-- 2.6 Результаты сессий
CREATE TABLE dbo.TypingResults (
    ResultId        BIGINT IDENTITY(1,1) NOT NULL,
    UserId          INT                  NOT NULL,
    DictionaryId    INT                  NOT NULL,
    GrossWpm        DECIMAL(6,2)         NOT NULL,
    NetWpm          DECIMAL(6,2)         NOT NULL,
    Cpm             DECIMAL(6,2)         NOT NULL,
    Accuracy        DECIMAL(5,2)         NOT NULL,
    ErrorCount      INT                  NOT NULL,
    DurationSeconds DECIMAL(7,2)         NOT NULL,
    CreatedAt       DATETIME2(0)         NOT NULL CONSTRAINT DF_TypingResults_CreatedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_TypingResults PRIMARY KEY CLUSTERED (ResultId),
    CONSTRAINT FK_TypingResults_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
        ON DELETE CASCADE
        ON UPDATE CASCADE,
    CONSTRAINT FK_TypingResults_Dictionaries FOREIGN KEY (DictionaryId)
        REFERENCES dbo.Dictionaries (DictionaryId)
        ON DELETE NO ACTION
        ON UPDATE CASCADE,
    CONSTRAINT CK_TypingResults_GrossWpm CHECK (GrossWpm >= 0),
    CONSTRAINT CK_TypingResults_NetWpm CHECK (NetWpm >= 0),
    CONSTRAINT CK_TypingResults_Cpm CHECK (Cpm >= 0),
    CONSTRAINT CK_TypingResults_Accuracy CHECK (Accuracy BETWEEN 0.00 AND 100.00),
    CONSTRAINT CK_TypingResults_ErrorCount CHECK (ErrorCount >= 0),
    CONSTRAINT CK_TypingResults_Duration CHECK (DurationSeconds > 0)
);
GO

-- 2.7 Поклавишная телеметрия (1:N к сессии)
CREATE TABLE dbo.KeystrokeTelemetry (
    TelemetryId         BIGINT IDENTITY(1,1) NOT NULL,
    ResultId            BIGINT               NOT NULL,
    CharIndex           INT                  NOT NULL,
    ExpectedChar        NVARCHAR(10)         NOT NULL,
    ActualChar          NVARCHAR(10)         NOT NULL,
    IsCorrect           BIT                  NOT NULL,
    DwellTimeMs         INT                  NOT NULL,
    FlightTimeMs        INT                  NOT NULL,
    KeyCode             INT                  NOT NULL,
    TimestampOffsetMs   INT                  NOT NULL,
    
    CONSTRAINT PK_KeystrokeTelemetry PRIMARY KEY CLUSTERED (TelemetryId),
    CONSTRAINT FK_KeystrokeTelemetry_Results FOREIGN KEY (ResultId)
        REFERENCES dbo.TypingResults (ResultId)
        ON DELETE CASCADE
        ON UPDATE CASCADE,
    CONSTRAINT CK_KeystrokeTelemetry_CharIndex CHECK (CharIndex >= 0),
    CONSTRAINT CK_KeystrokeTelemetry_DwellTime CHECK (DwellTimeMs >= 0),
    CONSTRAINT CK_KeystrokeTelemetry_FlightTime CHECK (FlightTimeMs >= 0),
    CONSTRAINT CK_KeystrokeTelemetry_Offset CHECK (TimestampOffsetMs >= 0)
);
GO

-- 2.8 Индексы
CREATE NONCLUSTERED INDEX IX_UserRoles_RoleId ON dbo.UserRoles (RoleId);
CREATE NONCLUSTERED INDEX IX_TypingResults_UserId_CreatedAt ON dbo.TypingResults (UserId, CreatedAt DESC) INCLUDE (NetWpm, Accuracy, Cpm);
CREATE NONCLUSTERED INDEX IX_TypingResults_DictionaryId ON dbo.TypingResults (DictionaryId) INCLUDE (NetWpm, Accuracy);
CREATE NONCLUSTERED INDEX IX_KeystrokeTelemetry_ResultId_CharIndex ON dbo.KeystrokeTelemetry (ResultId, CharIndex) INCLUDE (IsCorrect, DwellTimeMs, FlightTimeMs, ExpectedChar, ActualChar);
CREATE NONCLUSTERED INDEX IX_Dictionaries_Language_Difficulty ON dbo.Dictionaries (LanguageCode, DifficultyLevel, IsActive);
GO

-- 3. ЗАПОЛНЕНИЕ ДАННЫМИ
SET NOCOUNT ON;
BEGIN TRANSACTION;

-- Роли
INSERT INTO dbo.Roles (RoleName, Description) VALUES
(N'Administrator', N'Полный доступ к управлению словарями, пользователями и системным журналам.'),
(N'User',          N'Стандартный зарегистрированный пользователь: тренировки, история, аналитика.'),
(N'Guest',         N'Гостевой режим для быстрого тестирования без сохранения истории.');

-- Пользователи
DECLARE @DefaultSalt VARBINARY(16) = 0x0123456789ABCDEF0123456789ABCDEF;
DECLARE @DefaultHash VARBINARY(64) = 0xBA3253876AEDDA6B39C4D3BB5F066FB75B3B50741FA6744BD2E8865C08AE6238;

INSERT INTO dbo.Users (Username, Email, PasswordHash, Salt, IsActive, LastLoginAt) VALUES
(N'admin',        N'admin@bsuir.by',                     @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'kolesnik',     N'vladislav.kolesnik@student.bsuir.by', @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'alexey_demo',  N'alexey.demo@bsuir.by',               @DefaultHash, @DefaultSalt, 1, DATEADD(DAY, -1, SYSDATETIME()));

-- Роли пользователей
INSERT INTO dbo.UserRoles (UserId, RoleId) VALUES
(1, 1),
(1, 2),
(2, 2),
(3, 2);

-- Настройки
INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph) VALUES
(1, N'Matrix', 24, 0, 0, 1),
(2, N'Dark',   26, 1, 1, 1),
(3, N'Nord',   22, 1, 1, 1);

-- Текстовые словари
INSERT INTO dbo.Dictionaries (Title, TextContent, LanguageCode, DifficultyLevel, SymbolCount, IsActive) VALUES
(
    N'Основы слепого набора: опорный ряд',
    N'фыва олдж фыва олдж ао влад жало вода ложа лава фол фал шов довод',
    N'ru-RU', N'Beginner', 66, 1
),
(
    N'Реляционные базы данных и язык SQL',
    N'Реляционная база данных представляет собой структурированную совокупность отношений, состоящих из кортежей и атрибутов. Язык структурированных запросов SQL обеспечивает декларативное манипулирование данными, управление транзакциями и разграничение прав доступа в многопользовательской среде СУБД.',
    N'ru-RU', N'Intermediate', 302, 1
),
(
    N'Транзакции, уровни изоляции и нормализация',
    N'Фундаментальные принципы ACID гарантируют атомарность, согласованность, изолированность и долговечность фиксации изменений. Приведение отношений к третьей нормальной форме исключает аномалии модификации, транзитивные функциональные зависимости и избыточное дублирование первичных данных.',
    N'ru-RU', N'Advanced', 300, 1
),
(
    N'Touch Typing Fundamentals: Home Row',
    N'asdf jkl; asdf jkl; ask dad fall glad flask half salad alfa flask dash',
    N'en-US', N'Beginner', 71, 1
),
(
    N'Database Management Systems Architecture',
    N'A relational database management system provides transaction safety, physical data independence, and concurrent access control. Index structures like B-Trees optimize query execution and search latency.',
    N'en-US', N'Intermediate', 208, 1
),
(
    N'Keystroke Dynamics and Biometric Analytics',
    N'Keystroke dynamics leverage dwell time and flight time distributions to identify individual typing cadence, motor fatigue, and potential authentication anomalies within high-precision desktop telemetry engines.',
    N'en-US', N'Advanced', 227, 1
);

-- Результаты тренировок
INSERT INTO dbo.TypingResults (UserId, DictionaryId, GrossWpm, NetWpm, Cpm, Accuracy, ErrorCount, DurationSeconds, CreatedAt) VALUES
(2, 1, 68.50, 65.20, 326.00, 98.48, 1, 12.15, DATEADD(DAY, -3, SYSDATETIME())),
(2, 2, 74.20, 71.80, 359.00, 97.68, 7, 50.48, DATEADD(DAY, -2, SYSDATETIME())),
(2, 2, 82.40, 80.10, 400.50, 98.67, 4, 45.24, DATEADD(DAY, -1, SYSDATETIME())),
(2, 3, 76.50, 73.40, 367.00, 96.00, 12, 49.05, SYSDATETIME()),
(3, 1, 45.00, 41.50, 207.50, 93.93, 4, 19.07, DATEADD(DAY, -1, SYSDATETIME()));

-- Пример телеметрии
DECLARE @FirstResultId BIGINT = (SELECT TOP 1 ResultId FROM dbo.TypingResults WHERE UserId = 2 ORDER BY ResultId ASC);

INSERT INTO dbo.KeystrokeTelemetry (ResultId, CharIndex, ExpectedChar, ActualChar, IsCorrect, DwellTimeMs, FlightTimeMs, KeyCode, TimestampOffsetMs) VALUES
(@FirstResultId, 0,  N'ф', N'ф', 1, 85,  0,   65, 0),
(@FirstResultId, 1,  N'ы', N'ы', 1, 92,  110, 83, 195),
(@FirstResultId, 2,  N'в', N'в', 1, 78,  95,  68, 368),
(@FirstResultId, 3,  N'а', N'а', 1, 88,  102, 70, 558),
(@FirstResultId, 4,  N' ', N' ', 1, 110, 80,  32, 748),
(@FirstResultId, 5,  N'о', N'о', 1, 90,  115, 74, 953),
(@FirstResultId, 6,  N'л', N'л', 1, 82,  105, 75, 1140),
(@FirstResultId, 7,  N'д', N'д', 1, 80,  98,  76, 1318),
(@FirstResultId, 8,  N'ж', N'ж', 1, 95,  112, 186, 1510),
(@FirstResultId, 9,  N' ', N' ', 1, 105, 85,  32, 1700),
(@FirstResultId, 10, N'ф', N'ы', 0, 75,  140, 83, 1915),
(@FirstResultId, 11, N'ы', N'ы', 1, 90,  130, 83, 2135);

COMMIT TRANSACTION;
GO

-- 4. ХРАНИМЫЕ ПРОЦЕДУРЫ И ПРЕДСТАВЛЕНИЯ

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

PRINT '============================================================================';
PRINT 'БАЗА ДАННЫХ TypingTrainerDb УСПЕШНО РАЗВЕРНУТА И ГОТОВА К РАБОТЕ!';
PRINT '============================================================================';
GO
