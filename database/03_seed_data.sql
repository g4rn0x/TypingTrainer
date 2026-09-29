-- ============================================================================
-- Скрипт 03: Заполнение базы данных начальными и демонстрационными данными
-- База данных: TypingTrainerDb
-- ============================================================================

USE [TypingTrainerDb];
GO

SET NOCOUNT ON;
BEGIN TRANSACTION;

-- 1. Системные роли
INSERT INTO dbo.Roles (RoleName, Description) VALUES
(N'Administrator', N'Полный доступ к управлению словарями, пользователями и системным журналам.'),
(N'User',          N'Стандартный зарегистрированный пользователь: тренировки, история, аналитика.'),
(N'Guest',         N'Гостевой режим для быстрого тестирования без сохранения истории.');
GO

-- 2. Пользователи
-- Хеши и соли сгенерированы в тестовом формате для демонстрации структуры
DECLARE @DefaultSalt VARBINARY(16) = 0x0123456789ABCDEF0123456789ABCDEF;
DECLARE @DefaultHash VARBINARY(64) = 0xBA3253876AEDDA6B39C4D3BB5F066FB75B3B50741FA6744BD2E8865C08AE6238;

INSERT INTO dbo.Users (Username, Email, PasswordHash, Salt, IsActive, LastLoginAt) VALUES
(N'admin',        N'admin@bsuir.by',                     @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'kolesnik',     N'vladislav.kolesnik@student.bsuir.by', @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'alexey_demo',  N'alexey.demo@bsuir.by',               @DefaultHash, @DefaultSalt, 1, DATEADD(DAY, -1, SYSDATETIME()));
GO

-- 3. Назначение ролей пользователям
INSERT INTO dbo.UserRoles (UserId, RoleId) VALUES
(1, 1), -- admin -> Administrator
(1, 2), -- admin -> User
(2, 2), -- kolesnik -> User
(3, 2); -- alexey_demo -> User
GO

-- 4. Персональные настройки пользователей
INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph) VALUES
(1, N'Matrix', 24, 0, 0, 1),
(2, N'Dark',   26, 1, 1, 1),
(3, N'Nord',   22, 1, 1, 1);
GO

-- 5. Каталог тренировочных текстов (Словари)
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
GO

-- 6. Демонстрационные результаты тренировок (TypingResults)
INSERT INTO dbo.TypingResults (UserId, DictionaryId, GrossWpm, NetWpm, Cpm, Accuracy, ErrorCount, DurationSeconds, CreatedAt) VALUES
(2, 1, 68.50, 65.20, 326.00, 98.48, 1, 12.15, DATEADD(DAY, -3, SYSDATETIME())),
(2, 2, 74.20, 71.80, 359.00, 97.68, 7, 50.48, DATEADD(DAY, -2, SYSDATETIME())),
(2, 2, 82.40, 80.10, 400.50, 98.67, 4, 45.24, DATEADD(DAY, -1, SYSDATETIME())),
(2, 3, 76.50, 73.40, 367.00, 96.00, 12, 49.05, SYSDATETIME()),
(3, 1, 45.00, 41.50, 207.50, 93.93, 4, 19.07, DATEADD(DAY, -1, SYSDATETIME()));
GO

-- 7. Поклавишная телеметрия для первой сессии пользователя kolesnik (фрагмент)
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
(@FirstResultId, 10, N'ф', N'ы', 0, 75,  140, 83, 1915), -- Ошибка: нажал 'ы' вместо 'ф'
(@FirstResultId, 11, N'ы', N'ы', 1, 90,  130, 83, 2135);
GO

COMMIT TRANSACTION;
PRINT 'Начальные данные успешно загружены в базу данных TypingTrainerDb.';
GO
