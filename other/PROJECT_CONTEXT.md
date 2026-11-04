# Контекст проекта: АИС «Клавиатурный тренажер» (Веб-приложение ASP.NET Core)

## 1. Основные цели и назначение системы
- **Тип проекта**: Курсовая работа по дисциплине «Системы управления базами данных» (БГУИР, ФИТУ, каф. ИТАС).
- **Студент**: Колесник Владислав Александрович, группа 420604.
- **Тема**: Автоматизированная информационная система расчёта скорости набора текста (Клавиатурный тренажёр) с расширенной аналитикой, ролевой моделью и формированием отчётности.
- **Формат реализации**: Полноценное клиент-серверное веб-приложение на платформе ASP.NET Core (.NET 10):
  1. **Серверный уровень (Web API)**: Высокопроизводительный сервер на Kestrel, Minimal APIs, внедрение зависимостей (Dependency Injection), фоновые службы (Background Hosted Services), пользовательские Middleware (логирование, глобальный перехват исключений, Rate Limiting).
  2. **Клиентский уровень (SPA)**: Адаптивный веб-интерфейс в `wwwroot` (HTML5, CSS3, Vanilla JS), стилизованный под Catppuccin Mocha/Latte с поддержкой Monkeytype-подобных сегментированных контролов, переключением тем оформления и языков интерфейса (RU / EN).
  3. **СУБД**: Microsoft SQL Server 2022/2025 Express (`TypingTrainerDb`).
- **Ветвление репозитория**: Вся десктопная реализация (WPF / MVVM) сохранена в специализированной ветке `desktop-ado-net`, а в ветке `master` проект полностью сфокусирован на веб-приложении ASP.NET Core.
- **Стандарт оформления документации**: СТП 01-2024 «Общие требования к дипломным проектам (работам) и курсовым работам».

---

## 2. Личный практический опыт автора как бенчмарк системы
Выбор темы («Клавиатурный тренажёр с расширенной аналитикой и телеметрией») основан на многолетнем личном опыте автора в культуре слепой машинописи:
- **Клавогонки (профиль `GarN0x`, ID ур. 14)**: высший ранг **«Супермен»** (600+ зн/мин). Суммарный пробег — **4 623 текста**, абсолютный рекорд в режиме «Обычный» — **612 CPM**, в «Кибертексте» — **660 CPM**.
- **10FastFingers (профиль `Its_GarNoX`, ID: 3629680)**: лучший результат — **139 WPM** (~695 CPM) в обычном русском словаре, средняя скорость — **119 WPM**, точность — **92.1%**. Общий объем — **1 477 тестов** (116 412 слов). Топ-41 (2024) и Топ-53 (2025) по русскому продвинутому словарю.
- **Monkeytype (профиль `GarN0x21`)**: суммарно завершено **1 536 тестов** (более 77 900 слов). Рекорды: 15 сек — **147 WPM**, 30 сек — **143 WPM**, 60 сек — **139 WPM**, 10 слов — **173 WPM** (100% acc).

---

## 3. Технологический стек и архитектурные решения

### 3.1. Стек технологий
- **Язык и платформа**: C# 13 / .NET 10.
- **Серверная часть**: ASP.NET Core Minimal APIs, Dependency Injection, Middleware обработки ошибок, Middleware логирования, Middleware Rate Limiting, Swagger/OpenAPI.
- **Клиентская часть**: Single Page Application (HTML5, современный CSS3 с CSS Custom Properties, Vanilla JavaScript ES6+), SVG-графики метрик, переключатель локализации UI (RU/EN), минималистичные монохромные векторные иконки.
- **СУБД**: Microsoft SQL Server (2019 / 2022 / 2025 Express).
- **Доступ к данным**: Чистый ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlTransaction` из `Microsoft.Data.SqlClient`), пакетная вставка `SqlBulkCopy`, параметризованные SQL-запросы, хранимые процедуры и представления. Запрет ORM строго соблюден.
- **Криптография**: PBKDF2 (100 000 итераций) с криптографически стойкой 128-битной солью.
- **Почта**: Интеграция с SMTP (Mail.ru) через `MailKit` с таймером 5 минут и предварительной валидацией логина/почты.
- **Отчеты**: Экспорт таблицы лидеров в OpenXML Excel (.xlsx) через `ClosedXML` с поддержкой текущей фильтрации по режимам, сложности и языкам.

### 3.2. Архитектура решения (N-Tier / Clean Architecture)
```
[ Presentation Layer / Frontend & API ]
  └── TypingTrainer.WebApi (Веб-сервер: REST API, Middlewares, SPA-интерфейс в wwwroot)
      ├── Endpoints: AuthEndpoints, DictionaryEndpoints, SessionEndpoints, LeaderboardEndpoints, UserEndpoints, AnalyticsEndpoints
      ├── Middlewares: ExceptionHandlingMiddleware, RequestLoggingMiddleware, RateLimitingMiddleware
      ├── BackgroundServices: TelemetryBackgroundWorker, ExpiredCodesCleanupWorker
      └── wwwroot: index.html, css/style.css, js/app.js (SPA клиент)

[ Business Logic Layer (BLL) ]
  ├── AuthService (аутентификация, валидация, хеширование паролей PBKDF2)
  ├── TypingSessionService (FSM-автомат набора текста, отслеживание ошибок, Ctrl+Backspace)
  ├── MetricsCalculator (Gross WPM, Net WPM, CPM, Accuracy, Consistency)
  ├── SmtpEmailSender (отправка кодов верификации через MailKit)
  ├── ExcelReportService (генерация Excel-файлов OpenXML ClosedXML)
  └── JsonExportImportService (импорт и экспорт словарей в JSON)

[ Data Access Layer (DAL) - Чистый ADO.NET ]
  ├── DbConnectionFactory (управление пулом подключений)
  ├── UserRepository (CRUD пользователей, роли, смена прав, блокировка, транзакции, защита admin)
  ├── DictionaryRepository (каталог словарей, фильтрация по языкам, сложности, категориям)
  └── TypingResultRepository (сохранение результатов, вызов sp_SaveTypingSession, sp_GetUserSpeedProgress, vw_UserLeaderboard, SqlBulkCopy)

[ Domain Layer ]
  ├── Entities: User, Dictionary, TypingResult, KeystrokeTelemetry, UserSetting, Role
  └── Models: UserLeaderboardEntry, TextSegment, TypingMetricsSnapshot

[ Database (Microsoft SQL Server) ]
  ├── База данных: TypingTrainerDb (7 таблиц, 3NF/BCNF)
  ├── Хранимые процедуры: dbo.sp_SaveTypingSession, dbo.sp_GetUserSpeedProgress
  └── Представления: dbo.vw_UserLeaderboard
```

---

## 4. Статус выполнения функциональных требований (100% завершено)

| № | Функция | Статус | Реализация в веб-приложении |
|---|---|---|---|
| 1 | Работа с БД (SQL Server) | Завершено | Чистый ADO.NET, параметризованные команды, транзакции `SqlTransaction`, `SqlBulkCopy`, процедуры `sp_SaveTypingSession`, `sp_GetUserSpeedProgress`. |
| 2 | Интеграция с E-mail | Завершено | Реальная отправка кодов подтверждения через Mail.ru SMTP (`MailKit`), проверка уникальности перед отправкой, таймер на 5 минут. |
| 3 | Вход пользователя и Гостя | Завершено | Авторизация с PBKDF2-хешированием; для гостя доступен мгновенный запуск без сохранения в историю. После входа/выхода автоматический переход к тесту. |
| 4 | Вход администратора и управление | Завершено | Назначение администраторов, блокировка пользователей («Блок»/«Разблок» с защитой системного admin), удаление аккаунтов. |
| 5 | Работа со статусами и защитой | Завершено | Переключение статуса `IsActive`, каскадное удаление аккаунтов со всеми тестами и настройками (`ON DELETE CASCADE`), аппаратная защита admin. |
| 6 | JSON-импорт и экспорт | Завершено | Экспорт и импорт словарей через `JsonExportImportService` в панели администратора. |
| 7 | Отчеты в Excel (.xlsx) | Завершено | Выгрузка таблицы лидеров в Excel (.xlsx) через `ClosedXML` с учетом установленных фильтров (режим, сложность, язык). |
| 8 | Защита данных | Завершено | Соль 128 бит, алгоритм PBKDF2-SHA512, 100 000 итераций, параметризация против SQL-инъекций, Rate Limiting. |
| 9 | История тестов и профиль | Завершено | Фильтрация по режимам/сложности/языкам, профиль открывается по клику на бейдж пользователя сверху, удаление аккаунта скрыто для администратора. |
| 10 | Мультиязычный интерфейс и темы | Завершено | Переключение тем Dark / Light с минималистичными векторными иконками, переключатель языка интерфейса (RU / EN), словари ru-RU и en-US. |
| 11 | Аналитика данных | Завершено | Расчет Net/Gross WPM, темпа CPM, точности и ритма (Consistency) по стандартам Monkeytype; расстояние Левенштейна. |

---

## 5. Документация и версионирование
- **`версии_курсовой/КТ1_Записка.docx`**: закрытый архивный чистовик этапа КТ1.
- **`версии_курсовой/КТ2_Записка.docx`**: актуальный чистовик этапа КТ2, полностью адаптированный под архитектуру ASP.NET Core Web API + SPA.
- **`версии_курсовой/Курсовая_работа_Полная.docx`**: итоговая сводная записка курсовой работы.
- **`диаграммы/`**: диаграммы в формате draw.io (ER-диаграмма, Use Case, классов, последовательности).
- **`ARCHITECTURE_GUIDE.md`**: углубленное техническое руководство по веб-архитектуре, SOLID/ACID/KISS/YAGNI/DRY, чистому ADO.NET vs ORM, Minimal APIs и устройству SPA-клиента.

---

## 6. Матрица соответствия компетенциям программы бекенд-стажировки

Проект спроектирован и реализован с полным практическим покрытием всех 6 фундаментальных блоков технологического роадмапа:

### Блок 1 — Основы разработки
- **ООП**: Инкапсуляция доменных сущностей (`User`, `TypingResult`, `KeystrokeTelemetry`), полиморфизм и абстракция через контракты (`IUserRepository`, `IAuthService`, `ITypingSessionService`, `IAlgorithmService`, `IEmailSender`).
- **SOLID**:
  - *Single Responsibility*: Изолированные сервисы (`PasswordHasher`, `MetricsCalculator`, `ExcelReportService`, `VerificationCodeStore`, `RateLimitingMiddleware`).
  - *Open/Closed*: Расширяемость через интерфейсы без изменения существующего кода.
  - *Liskov Substitution*: Взаимозаменяемость реализаций репозиториев и сервисов.
  - *Interface Segregation*: Точечные интерфейсы вместо монолитных контрактов.
  - *Dependency Inversion*: Сервисы и эндпоинты зависят исключительно от интерфейсных абстракций, разрешаемых IoC-контейнером.
- **Паттерны проектирования**:
  - *Repository*: `UserRepository`, `TypingResultRepository`, `DictionaryRepository`.
  - *Factory Method*: `DbConnectionFactory` (`IDbConnectionFactory`).
  - *Middleware / Chain of Responsibility*: Конвейер перехвата ошибок, логирования и Rate Limiting.
  - *Prefix Tree (Trie)*: Потокобезопасное префиксное дерево для словарного поиска.
  - *Dynamic Programming / Strategy*: Расстояние Левенштейна с бэктрекингом операций.
  - *Finite State Machine (FSM)*: Управление жизненным циклом сессии печати.
- **Алгоритмы сортировок**: Обобщённая быстрая сортировка `QuickSort<T>(IList<T>, IComparer<T>)` с разделением Ломуто/Хоара.
- **Структуры данных**: `Trie` (Prefix Tree), `ConcurrentQueue<T>`, `ConcurrentDictionary<TKey, TValue>`, `List<T>`, `Dictionary<TKey, TValue>`, матрицы $O(N \times M)$.
- **DRY, KISS, YAGNI**: Чистая архитектура без дублирования логики и избыточных зависимостей.

### Блок 2 — HTTP
- **HTTP методы**: Полная поддержка стандартов REST (`GET`, `POST`, `PUT`, `DELETE`).
- **Коды состояния ответа**: Семантически корректные ответы API:
  - `200 OK` — успешное чтение/обновление;
  - `201 Created` — создание пользователя/словаря/сессии с заголовком `Location`;
  - `202 Accepted` — асинхронный приём телеметрии в фоновую очередь;
  - `400 Bad Request` — ошибки валидации входных данных;
  - `401 Unauthorized` — неверные учетные данные;
  - `403 Forbidden` — запрет операций с системным администратором;
  - `404 Not Found` — отсутствие запрашиваемой сущности;
  - `409 Conflict` — попытка регистрации дублирующегося логина или email;
  - `429 Too Many Requests` — срабатывание защитного Rate Limiting с заголовком `Retry-After`;
  - `500 Internal Server Error` — перехват непредвиденных исключений с ProblemDetails.
- **HTTPS & MIME**: Безопасные соединения Kestrel, потоковая отдача бинарных отчетов Excel (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`).

### Блок 3 — Git
- **Ветвление**: Выделение ветки `desktop-ado-net` под архивную настольную реализацию WPF и фокусировка ветки `master` на серверном веб-приложении ASP.NET Core.
- **Атомарные коммиты**: Осмысленные сообщения коммитов, отражающие функциональные приращения.
- **Работа с репозиторием**: Чистая рабочая директория, исключение временных и сгенерированных файлов (`.gitignore`).

### Блок 4 — C#
- **Типы данных**: Строгая типизация, Nullable Reference Types (`#nullable enable`), records (`TextComparisonResult`, `SlidingWindowPoint`), enums (`SessionState`, `DifficultyLevel`, `CharState`, `UserRoleType`), structs.
- **Классы, интерфейсы и абстрактные классы**: Доменные модели, сервисные контракты и базовые типы.
- **Циклы и ветвления**: Pattern matching switch-выражения (`switch { ... }`), диапазоны и индексы (`[^1]`).
- **Работа со строками**: `StringBuilder`, строковая интерполяция `$""`, `ReadOnlySpan<char>`.
- **Коллекции**: `List<T>`, `IReadOnlyList<T>`, `ConcurrentQueue<T>`, `ConcurrentDictionary<K, V>`.
- **Обработка исключений**: Иерархия типизированных доменных исключений (`TypingTrainerException`, `ValidationException`, `EntityNotFoundException`, `DatabaseAccessException`, `AuthenticationException`), блоки `try-catch-finally`.
- **Generics**: Обобщённые классы и методы с ограничениями `where T : class`, `ApiResponse<T>`, `PagedResult<T>`, `QuickSort<T>`.
- **Многопоточное программирование**: `ConcurrentQueue`, `ConcurrentDictionary`, `Channel<T>`, синхронизация `lock`, координация через `CancellationToken`.
- **Асинхронное программирование**: Использование `async` / `await`, `Task`, `Task<T>`, `ValueTask`, `IAsyncEnumerable`.
- **LINQ**: Фильтрация (`Where`), проекции (`Select`), сортировки (`OrderByDescending`), группировки (`GroupBy`), агрегаты (`Sum`, `Average`, `Count`).

### Блок 5 — ASP.NET Core
- **Начало работы**: Инициализация через `WebApplication.CreateBuilder` и Minimal APIs (.NET 10).
- **Request pipeline**: Тонко настроенный конвейер Middleware (`Routing` -> `StaticFiles` -> `Custom Middlewares` -> `Endpoints`).
- **Middlewares**:
  - `ExceptionHandlingMiddleware` — глобальный перехват и унифицированный формат ошибок.
  - `RequestLoggingMiddleware` — высокоточное логирование HTTP-запросов и времени выполнения (`Stopwatch`).
  - `RateLimitingMiddleware` — скользящее окно запросов по IP для предотвращения DDoS и подбора паролей.
- **DI и циклы жизнедеятельности**:
  - `AddScoped`: Репозитории данных (`IUserRepository`, `ITypingResultRepository`, `IDictionaryRepository`) и прикладные сервисы (`IAuthService`).
  - `AddSingleton`: Потокобезопасные сервисы (`IDbConnectionFactory`, `IPasswordHasher`, `IMetricsCalculator`, `IExcelReportService`, `IAlgorithmService`, `ITelemetryQueue`, `IVerificationCodeStore`).
  - `AddHostedService`: Фоновые сервисы обработки очередей (`TelemetryBackgroundWorker`, `ExpiredCodesCleanupWorker`).

### Блок 6 — SQL & Реляционные базы данных
- **Построение схемы баз данных**: 3NF, первичные и внешние ключи, `ON DELETE CASCADE`, ограничения `CHECK`, значения `DEFAULT`, уникальные индексы `UNIQUE`.
- **SQL**: Явные параметризованные запросы, `JOIN`, агрегаты, представления (`dbo.vw_UserLeaderboard`), процедуры (`dbo.sp_SaveTypingSession`, `dbo.sp_GetUserSpeedProgress`).
- **Транзакции & ACID**:
  - Прямое управление транзакциями `SqlTransaction` через чистый ADO.NET (`Microsoft.Data.SqlClient`).
  - Гарантия атомарности, согласованности, изолированности и долговечности.
  - Высокоскоростная пакетная бинарная вставка телеметрии через `SqlBulkCopy`.

---

## 7. Правила описания взаимодействия с нейросетью (для записки)
- Промпты и сценарии взаимодействия с ИИ описывать **реалистично и без выдумывания**: не приписывать разработчику ручной поиск технических багов или прямую диктовку внутренних имён методов/классов в запросах, если эти детали выбирал агент.
- Стиль промптов разработчика: **абстрактно-целевое делегирование**, минимально структурированное **нумерованными пунктами** с пояснениями в скобках и аккуратной орфографией/пунктуацией (без лишних низкоуровневых технических подробностей — с опорой на то, что агент подбирает оптимальную реализацию и поясняет изменения).
