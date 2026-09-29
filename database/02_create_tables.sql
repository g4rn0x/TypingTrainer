-- ============================================================================
-- Скрипт 02: Создание таблиц, первичных/внешних ключей и ограничений целостности
-- Соответствует логической схеме и ER-модели курсового проекта
-- База данных: TypingTrainerDb
-- ============================================================================

USE [TypingTrainerDb];
GO

-- 1. Таблица системных ролей (Roles)
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL
    DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles (
    RoleId          INT IDENTITY(1,1) NOT NULL,
    RoleName        NVARCHAR(50)      NOT NULL,
    Description     NVARCHAR(255)     NULL,
    CreatedAt       DATETIME2(0)      NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT SYSDATETIME(),
    
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

-- 2. Таблица учетных записей пользователей (Users)
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
    DROP TABLE dbo.Users;
GO

CREATE TABLE dbo.Users (
    UserId          INT IDENTITY(1,1) NOT NULL,
    Username        NVARCHAR(50)      NOT NULL,
    Email           NVARCHAR(100)     NOT NULL,
    PasswordHash    VARBINARY(64)     NOT NULL, -- Хеш SHA-512 / PBKDF2
    Salt            VARBINARY(16)     NOT NULL, -- Криптографическая соль (128 бит)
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

-- 3. Связующая таблица пользователей и ролей (UserRoles, M:N)
IF OBJECT_ID(N'dbo.UserRoles', N'U') IS NOT NULL
    DROP TABLE dbo.UserRoles;
GO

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

-- 4. Таблица персональных настроек интерфейса (UserSettings, 1:1)
IF OBJECT_ID(N'dbo.UserSettings', N'U') IS NOT NULL
    DROP TABLE dbo.UserSettings;
GO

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

-- 5. Каталог тренировочных текстов и словарей (Dictionaries)
IF OBJECT_ID(N'dbo.Dictionaries', N'U') IS NOT NULL
    DROP TABLE dbo.Dictionaries;
GO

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

-- 6. Результаты тренировочных сессий набора (TypingResults)
IF OBJECT_ID(N'dbo.TypingResults', N'U') IS NOT NULL
    DROP TABLE dbo.TypingResults;
GO

CREATE TABLE dbo.TypingResults (
    ResultId        BIGINT IDENTITY(1,1) NOT NULL,
    UserId          INT                  NOT NULL,
    DictionaryId    INT                  NOT NULL,
    GrossWpm        DECIMAL(6,2)         NOT NULL, -- Валовая скорость (слов/мин)
    NetWpm          DECIMAL(6,2)         NOT NULL, -- Чистая скорость с вычетом штрафов (WPM)
    Cpm             DECIMAL(6,2)         NOT NULL, -- Знаков в минуту (CPM)
    Accuracy        DECIMAL(5,2)         NOT NULL, -- Точность ввода в процентах (0.00 - 100.00)
    ErrorCount      INT                  NOT NULL, -- Количество ошибок
    DurationSeconds DECIMAL(7,2)         NOT NULL, -- Длительность сессии в секундах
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

-- 7. Детализированная поклавишная телеметрия сессии (KeystrokeTelemetry, 1:N)
IF OBJECT_ID(N'dbo.KeystrokeTelemetry', N'U') IS NOT NULL
    DROP TABLE dbo.KeystrokeTelemetry;
GO

CREATE TABLE dbo.KeystrokeTelemetry (
    TelemetryId         BIGINT IDENTITY(1,1) NOT NULL,
    ResultId            BIGINT               NOT NULL,
    CharIndex           INT                  NOT NULL, -- Индекс символа в тексте (от 0)
    ExpectedChar        NVARCHAR(10)         NOT NULL, -- Ожидаемый символ
    ActualChar          NVARCHAR(10)         NOT NULL, -- Фактически введенный символ
    IsCorrect           BIT                  NOT NULL, -- Флаг безошибочного ввода
    DwellTimeMs         INT                  NOT NULL, -- Время удержания клавиши (мс)
    FlightTimeMs        INT                  NOT NULL, -- Время перелета между клавишами (мс)
    KeyCode             INT                  NOT NULL, -- Виртуальный код клавиши (VirtualKey)
    TimestampOffsetMs   INT                  NOT NULL, -- Смещение времени от старта сессии (мс)
    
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

-- ============================================================================
-- Индексы для оптимизации выборок и внешних ключей
-- ============================================================================

CREATE NONCLUSTERED INDEX IX_UserRoles_RoleId
    ON dbo.UserRoles (RoleId);
GO

CREATE NONCLUSTERED INDEX IX_TypingResults_UserId_CreatedAt
    ON dbo.TypingResults (UserId, CreatedAt DESC)
    INCLUDE (NetWpm, Accuracy, Cpm);
GO

CREATE NONCLUSTERED INDEX IX_TypingResults_DictionaryId
    ON dbo.TypingResults (DictionaryId)
    INCLUDE (NetWpm, Accuracy);
GO

CREATE NONCLUSTERED INDEX IX_KeystrokeTelemetry_ResultId_CharIndex
    ON dbo.KeystrokeTelemetry (ResultId, CharIndex)
    INCLUDE (IsCorrect, DwellTimeMs, FlightTimeMs, ExpectedChar, ActualChar);
GO

CREATE NONCLUSTERED INDEX IX_Dictionaries_Language_Difficulty
    ON dbo.Dictionaries (LanguageCode, DifficultyLevel, IsActive);
GO

PRINT 'Все таблицы, ограничения целостности и индексы успешно созданы.';
GO
