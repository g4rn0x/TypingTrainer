-- ============================================================================

USE [TypingTrainerDb];
GO

SET NOCOUNT ON;
BEGIN TRANSACTION;

INSERT INTO dbo.Roles (RoleName, Description) VALUES
(N'Administrator', N'Полный доступ к управлению словарями, пользователями и системным журналам.'),
(N'User',          N'Стандартный зарегистрированный пользователь: тренировки, история, аналитика.'),
(N'Guest',         N'Гостевой режим для быстрого тестирования без сохранения истории.');
GO

DECLARE @DefaultSalt VARBINARY(16) = 0x0123456789ABCDEF0123456789ABCDEF;
DECLARE @DefaultHash VARBINARY(64) = 0xBA3253876AEDDA6B39C4D3BB5F066FB75B3B50741FA6744BD2E8865C08AE6238;

INSERT INTO dbo.Users (Username, Email, PasswordHash, Salt, IsActive, LastLoginAt) VALUES
(N'admin',        N'admin@bsuir.by',        @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'user_demo',    N'user.demo@bsuir.by',    @DefaultHash, @DefaultSalt, 1, SYSDATETIME()),
(N'alexey_demo',  N'alexey.demo@bsuir.by',  @DefaultHash, @DefaultSalt, 1, DATEADD(DAY, -1, SYSDATETIME()));
GO

INSERT INTO dbo.UserRoles (UserId, RoleId) VALUES
(1, 1), -- admin -> Administrator
(1, 2), -- admin -> User
(2, 2), -- user_demo -> User
(3, 2); -- alexey_demo -> User
GO

INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph) VALUES
(1, N'Matrix', 24, 0, 0, 1),
(2, N'Dark',   26, 1, 1, 1),
(3, N'Nord',   22, 1, 1, 1);
GO

INSERT INTO dbo.Dictionaries (Title, TextContent, LanguageCode, DifficultyLevel, Category, SymbolCount, IsActive) VALUES
(
    N'Базовые слова',
    N'и в не на я с что он а это как по но они к у же вы за его от о из ему тот было ей для если тебя свой мы себя их до вот уже когда кто чтобы все один где есть там только время жизнь рука дело глаз день слово человек место лицо работа раз друг голос дом сторона нога дверь конец час город вид земля свет мысль голова вопрос вечер стол дорога вода комната река ночь душа сила плечо закон семья разговор тело путь письмо народ число воздух час брат стена птица поле окно сон правда дерево книга минута смерть сердце палец лес вечер часть образ голос солнце утро ветер река земля край дело шаг палата',
    N'ru-RU', N'Beginner', N'Words', 594, 1
),
(
    N'Популярные слова',
    N'развитие ситуация возможность общество контроль решение результат организация требование качество процесс уровень задача проект направление управление программа структура деятельность система информация изменение принцип отношение анализ условие элемент фактор ресурс источник позиция исследование подход рынок продукт период область основа создание функция интерес влияние оценка производство перспектива сообщество концепция стратегия модель тенденция показатель потенциал способность реализация механизм стандарт эффективность преимущество приоритет категория',
    N'ru-RU', N'Intermediate', N'Words', 562, 1
),
(
    N'Сложные слова',
    N'высокопроизводительный конфигурация дифференциал синхронизация псевдослучайный конвергенция характеристика дезоксирибонуклеиновый тригонометрия архитектура транзакционность параллелепипед микропроцессорный оптимизация криптографический параметризованный идентификатор интерпретатор фундаментальный бескомпромиссный экстраординарный скрупулёзный гиперпространственный полиморфизм инвариантность деструктуризация асинхронность инкапсуляция масштабируемость автокомплит взаимозаменяемость',
    N'ru-RU', N'Advanced', N'Words', 485, 1
),
(
    N'Основы слепого набора',
    N'Быстрая и правильная печать требует спокойствия и внимания. Пальцы должны свободно лежать на клавиатуре, а взгляд направлен только на экран. Каждое нажатие клавиши становится автоматическим движением. Терпение и ежедневная практика обязательно приведут к высокой скорости набора.',
    N'ru-RU', N'Beginner', N'Text', 279, 1
),
(
    N'Реляционные базы данных',
    N'Реляционная модель данных основана на строгих математических концепциях теории множеств и предикатной логики. Таблицы связаны между собой через первичные и внешние ключи, что гарантирует ссылочную целостность информации. Язык структурированных запросов SQL позволяет эффективно извлекать и агрегировать большие массивы записей.',
    N'ru-RU', N'Intermediate', N'Text', 327, 1
),
(
    N'Пунктуация и специальный синтаксис',
    N'«Знание — сила», — утверждал Фрэнсис Бэкон (1561–1626). Архитектура современных распределённых систем требует строгого соблюдения принципов ACID: Atomicity, Consistency, Isolation, Durability. При проектировании высоконагруженных узлов (High Load) критически важно оптимизировать время отклика: latency < 15 мс; пропускная способность — более 10 000 RPS!',
    N'ru-RU', N'Advanced', N'Text', 354, 1
),
(
    N'Basic Words',
    N'the be to of and a in that have I it for not on with he as you do at this but his by from they we say her she or an will my one all would there their what so up out if about who get which go me when make can like time no just him know take people into year your good some could them see other than then now look only come its over think also back after use two how our work first well way even new want because any these give day most us',
    N'en-US', N'Beginner', N'Words', 437, 1
),
(
    N'Common Words',
    N'development situation opportunity society control decision result organization requirement quality process level project management program structure activity system information principle relation analysis condition element resource source position research approach market product period foundation function influence assessment perspective community concept strategy model potential performance advantage standard priority category mechanism',
    N'en-US', N'Intermediate', N'Words', 443, 1
),
(
    N'Advanced Vocabulary',
    N'cryptographic asynchronous synchronization deterministic polymorphism multithreading encapsulation dimensionality implementation configuration microarchitecture transcendental pseudorandom infrastructure interoperability vulnerability parallelization unconstrained maintainability decomposition orchestration telemetry benchmark reconciliation bidirectional transactional multidimensional',
    N'en-US', N'Advanced', N'Words', 388, 1
),
(
    N'Touch Typing Fundamentals',
    N'Touch typing is a vital skill that enhances productivity and accuracy. Keep your hands relaxed on the home row keys and maintain a steady rhythm. With regular practice and focus, your fingers will instinctively remember every key position without looking down at the keyboard.',
    N'en-US', N'Beginner', N'Text', 276, 1
),
(
    N'Relational Database Systems',
    N'A relational database organizes data into tables consisting of rows and columns. Primary keys uniquely identify records, while foreign keys maintain referential integrity across entities. Structured Query Language provides declarative syntax to filter, join, and aggregate datasets efficiently.',
    N'en-US', N'Intermediate', N'Text', 294, 1
),
(
    N'Punctuation and Syntax',
    N'As Donald Knuth once noted: "Premature optimization is the root of all evil (or at least most of it) in programming." Modern distributed architectures rely on ACID guarantees: consistency, isolation, and durability. Ensure your latency targets are met: p99 < 20 ms; throughput >= 15,000 req/sec!',
    N'en-US', N'Advanced', N'Text', 295, 1
);
GO

INSERT INTO dbo.TypingResults (UserId, DictionaryId, GrossWpm, NetWpm, Cpm, Accuracy, ErrorCount, DurationSeconds, CreatedAt) VALUES
(2, 1, 68.50, 65.20, 326.00, 98.48, 1, 12.15, DATEADD(DAY, -3, SYSDATETIME())),
(2, 2, 74.20, 71.80, 359.00, 97.68, 7, 50.48, DATEADD(DAY, -2, SYSDATETIME())),
(2, 2, 82.40, 80.10, 400.50, 98.67, 4, 45.24, DATEADD(DAY, -1, SYSDATETIME())),
(2, 3, 76.50, 73.40, 367.00, 96.00, 12, 49.05, SYSDATETIME()),
(3, 1, 45.00, 41.50, 207.50, 93.93, 4, 19.07, DATEADD(DAY, -1, SYSDATETIME()));
GO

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

-- Дополнительные тестовые учетные записи с историей результатов для демонстрации аналитики и поиска
DECLARE @ExtraSalt VARBINARY(16) = 0x0123456789ABCDEF0123456789ABCDEF;
DECLARE @ExtraHash VARBINARY(64) = 0xBA3253876AEDDA6B39C4D3BB5F066FB75B3B50741FA6744BD2E8865C08AE6238;

DECLARE @NewUsers TABLE (
    Username NVARCHAR(50),
    Email NVARCHAR(100),
    DaysAgo INT,
    Theme NVARCHAR(20)
);

INSERT INTO @NewUsers (Username, Email, DaysAgo, Theme) VALUES
(N'code_artisan',   N'code_artisan@bsuir.by',   14, N'Matrix'),
(N'byte_master',    N'byte_master@bsuir.by',    12, N'Nord'),
(N'type_guru',      N'type_guru@bsuir.by',      10, N'Dark'),
(N'type_storm',     N'type_storm@bsuir.by',     9,  N'Dark'),
(N'speed_falcon',   N'speed_falcon@bsuir.by',   8,  N'Nord'),
(N'speed_racer',    N'speed_racer@bsuir.by',    7,  N'Matrix'),
(N'key_ninja',      N'key_ninja@bsuir.by',      6,  N'Dark'),
(N'key_wizard',     N'key_wizard@bsuir.by',     6,  N'Nord'),
(N'qwerty_ghost',   N'qwerty_ghost@bsuir.by',   5,  N'Matrix'),
(N'qwerty_champ',   N'qwerty_champ@bsuir.by',   4,  N'Dark'),
(N'blind_touch',    N'blind_touch@bsuir.by',    4,  N'Nord'),
(N'blind_striker',  N'blind_striker@bsuir.by',  3,  N'Dark'),
(N'macro_pro',      N'macro_pro@bsuir.by',      2,  N'Matrix'),
(N'hacker_mode',    N'hacker_mode@bsuir.by',    2,  N'Dark'),
(N'syntax_god',     N'syntax_god@bsuir.by',     1,  N'Nord');

DECLARE @UName NVARCHAR(50), @UEmail NVARCHAR(100), @UDays INT, @UTheme NVARCHAR(20);
DECLARE @CreatedUserId INT;

DECLARE user_cursor CURSOR LOCAL FAST_FORWARD FOR
SELECT Username, Email, DaysAgo, Theme FROM @NewUsers;

OPEN user_cursor;
FETCH NEXT FROM user_cursor INTO @UName, @UEmail, @UDays, @UTheme;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = @UName)
    BEGIN
        INSERT INTO dbo.Users (Username, Email, PasswordHash, Salt, IsActive, CreatedAt, LastLoginAt)
        VALUES (@UName, @UEmail, @ExtraHash, @ExtraSalt, 1, DATEADD(DAY, -@UDays, SYSDATETIME()), DATEADD(HOUR, -(@UDays * 2), SYSDATETIME()));

        SET @CreatedUserId = SCOPE_IDENTITY();

        INSERT INTO dbo.UserRoles (UserId, RoleId)
        VALUES (@CreatedUserId, 2);

        INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph)
        VALUES (@CreatedUserId, @UTheme, 24, 1, 1, 1);

        INSERT INTO dbo.TypingResults (UserId, DictionaryId, GrossWpm, NetWpm, Cpm, Accuracy, ErrorCount, DurationSeconds, CreatedAt)
        VALUES
        (@CreatedUserId, 1,  55.0 + (@UDays * 1.5), 52.0 + (@UDays * 1.4), 260.0 + (@UDays * 7.0), 96.50, 2, 28.5, DATEADD(DAY, -@UDays, SYSDATETIME())),
        (@CreatedUserId, 2,  62.0 + (@UDays * 1.2), 59.5 + (@UDays * 1.1), 297.5 + (@UDays * 5.5), 97.20, 3, 34.2, DATEADD(DAY, -(@UDays - 1), SYSDATETIME())),
        (@CreatedUserId, 4,  70.0 + (@UDays * 1.8), 68.0 + (@UDays * 1.7), 340.0 + (@UDays * 8.5), 98.40, 1, 24.1, DATEADD(DAY, -(@UDays - 2), SYSDATETIME())),
        (@CreatedUserId, 5,  66.5 + (@UDays * 1.4), 63.8 + (@UDays * 1.3), 319.0 + (@UDays * 6.5), 96.90, 4, 38.6, DATEADD(DAY, -(@UDays - 2), SYSDATETIME())),
        (@CreatedUserId, 7,  58.0 + (@UDays * 2.1), 56.2 + (@UDays * 2.0), 281.0 + (@UDays * 10.0), 97.80, 2, 29.8, DATEADD(DAY, -(@UDays - 3), SYSDATETIME())),
        (@CreatedUserId, 8,  74.0 + (@UDays * 1.6), 71.5 + (@UDays * 1.5), 357.5 + (@UDays * 7.5), 98.10, 2, 31.4, DATEADD(DAY, -(@UDays - 3), SYSDATETIME())),
        (@CreatedUserId, 10, 81.0 + (@UDays * 1.1), 79.2 + (@UDays * 1.0), 396.0 + (@UDays * 5.0), 98.90, 1, 22.0, DATEADD(DAY, -(@UDays - 4), SYSDATETIME())),
        (@CreatedUserId, 11, 78.5 + (@UDays * 1.7), 75.8 + (@UDays * 1.6), 379.0 + (@UDays * 8.0), 97.50, 3, 35.9, DATEADD(DAY, -(@UDays - 4), SYSDATETIME()));
    END;

    FETCH NEXT FROM user_cursor INTO @UName, @UEmail, @UDays, @UTheme;
END;

CLOSE user_cursor;
DEALLOCATE user_cursor;
GO

COMMIT TRANSACTION;
PRINT 'Начальные данные успешно загружены в базу данных TypingTrainerDb.';
GO
