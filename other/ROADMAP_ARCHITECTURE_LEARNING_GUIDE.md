# Полное архитектурно-теоретическое руководство по Backend-разработке и проекту TypingTrainer

> **Назначение документа**: Комплексное обучающее и архитектурное руководство, составленное на основе теоретического роадмапа бэкенд-разработки (**Modsen Backend Development Roadmap / План развития кандидата .NET**) и исходного кода веб-приложения **«Клавиатурный тренажер»** (ASP.NET Core .NET 10, чистый ADO.NET, MS SQL Server, Vanilla JS SPA).
>
> Руководство **напрямую опирается на все 34 статьи и первоисточника**, указанные в оригинальном файле роадмапа (`MODSEN_План_развития_кандидата_NET_1.xlsx`: статьи *Metanit*, *MDN Web Docs*, *Блог СберТех Platform V*, *Habr*, *Refactoring Guru*, *Pro Git Book*, *Foxminded*, *Яндекс Практикум*, *LeetCode* и *Wikipedia*).
>
> Особое внимание уделено темам, отмеченным в плане как **«Нужно изучить»** и **«Слышал (но не могу объяснить)»**: **HTTPS**, **Транзакции и ACID**, **Асинхронное и многопоточное программирование в C#**, **Generics**, **Коллекции**, **LINQ**, **Обработка исключений**, **Внутреннее устройство ASP.NET Core** и **Сквозное взаимодействие ASP.NET с ADO.NET**.

---

## Содержание

1. [Матрица соответствия роадмапу со ссылками на первоисточники](#1-матрица-соответствия-роадмапу-со-ссылками-на-первоисточники)
2. [Блок 2: Сети, HTTP и глубокое погружение в HTTPS (Особый фокус)](#2-блок-2-сети-http-и-глубокое-погружение-в-https)
   - 2.1. Сетевая модель и протокол HTTP (Методы, Заголовки, Идемпотентность по MDN)
   - 2.2. Коды состояния ответа (2xx, 4xx, 5xx) по спецификации MDN в реальном API проекта
   - 2.3. Фундаментальная теория HTTPS: Симметричное и асимметричное шифрование
   - 2.4. Пошаговый TLS 1.3 Handshake, сертификаты X.509 и инфраструктура PKI
   - 2.5. Конфигурация HTTPS, HSTS и Kestrel в ASP.NET Core
3. [Блок 6: СУБД, Транзакции и свойства ACID (Особый фокус)](#3-блок-6-субд-транзакции-и-свойства-acid)
   - 3.1. Реляционная модель и схема БД `TypingTrainerDb` (по Foxminded)
   - 3.2. Синтаксис и возможности языка SQL (по Habr 564390)
   - 3.3. Теория транзакций и ACID в корпоративных системах (по СберТех Platform V)
   - 3.4. Аномалии параллельного доступа и 5 уровней изоляции транзакций
   - 3.5. Транзакции в ADO.NET: Построчный разбор `CreateUserWithRoleAndSettingsAsync`
   - 3.6. Транзакции в T-SQL: `SET XACT_ABORT ON` и процедура `sp_SaveTypingSession`
   - 3.7. Высокоскоростная пакетная вставка данных через протокол `SqlBulkCopy` (BCP)
4. [Блок 4: Платформа C# — Разбор тем по статьям Metanit](#4-блок-4-платформа-c--разбор-тем-по-статьям-metanit)
   - 4.1. Асинхронное программирование (`async`/`await`, `Task`, `ValueTask`, IOCP) — *Metanit 13.3*
   - 4.2. Многопоточное программирование (`ThreadPool`, `SemaphoreSlim`, `lock`, `Channel<T>`) — *Metanit 11.1*
   - 4.3. Обобщения (Generics) и ограничения (`where T : ...`) — *Metanit 3.12*
   - 4.4. Коллекции в .NET: Внутреннее устройство `List`, `Dictionary`, `ConcurrentDictionary`, `Trie` — *Metanit 4.5*
   - 4.5. Иерархия и стратегия обработки исключений в C# — *Metanit 2.14*
   - 4.6. Технология LINQ: Отложенное vs немедленное выполнение, агрегаты и группировки — *Metanit 15.1*
   - 4.7. Фундаментальные основы языка (Типы данных, Классы/Интерфейсы, Ветвления, Строки) — *Metanit 2.1, 3.1, 2.24, 7.1*
5. [Блок 5: Архитектура ASP.NET Core по статьям Metanit ASP.NET 6](#5-блок-5-архитектура-aspnet-core-по-статьям-metanit-aspnet-6)
   - 5.1. Жизненный цикл хоста и Minimal API (`WebApplicationBuilder`) — *Metanit 1.1*
   - 5.2. Конвейер обработки запросов (Request Pipeline) — *Metanit 2.2*
   - 5.3. Создание и разбор Middlewares (`ExceptionHandling`, `Logging`, `RateLimiting`) — *Metanit 2.3*
   - 5.4. Внедрение зависимостей (IoC / DI) и жизненные циклы (`Transient`, `Scoped`, `Singleton`) — *Metanit 4.1*
   - 5.5. Опасность «Captive Dependency» и её решение через `IServiceScopeFactory`
   - 5.6. Фоновые службы (`BackgroundService` и `IHostedService`)
6. [Сквозной путь запроса: Браузер → ASP.NET Core → ADO.NET → MS SQL Server](#6-сквозной-путь-запроса)
   - 6.1. Диаграмма последовательности полного цикла запроса сохранения сессии
   - 6.2. Пошаговая трассировка выполнения: от сетевого сокета до журнала WAL
   - 6.3. Архитектурное сравнение: Почему чистый ADO.NET, а не EF Core?
7. [Блоки 1, 3 и Алгоритмический практикум (LeetCode задачи из роадмапа)](#7-блоки-1-3-и-алгоритмический-практикум)
   - 7.1. Основы разработки: ООП, SOLID, Паттерны, DRY/KISS/YAGNI
   - 7.2. Управление версиями Git (по Pro Git Book)
   - 7.3. Разбор алгоритмических задач с LeetCode:
     - LeetCode #26: Remove Duplicates from Sorted Array
     - LeetCode #141: Linked List Cycle
     - LeetCode #387: First Unique Character in a String
     - LeetCode #70: Climbing Stairs
     - LeetCode #85: Maximal Rectangle
   - 7.4. Алгоритмические решения в проекте: Levenshtein DP, Trie, QuickSort, Sliding Window
8. [Шпаргалка для собеседования и защиты курсового проекта](#8-шпаргалка-для-собеседования-и-защиты)

---

## 1. Матрица соответствия роадмапу со ссылками на первоисточники

В таблице ниже приведены все темы роадмапа кандидата Modsen, **точные гиперссылки на статьи**, зафиксированные в оригинальном файле, текущий статус освоения и реализация в коде проекта.

| Блок                   | Тема из роадмапа                                          | Статья / Первоисточник из файла роадмапа                                                                                                                                                                                                                                                                 | Статус                              | Где реализовано в проекте TypingTrainer                                        | Файл в кодовой базе                                   |
| -------------------------- | ----------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------- | ---------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------- |
| **Блок 1**       | ООП                                                                  | [Wikipedia: ООП](https://ru.wikipedia.org/wiki/%D0%9E%D0%B1%D1%8A%D0%B5%D0%BA%D1%82%D0%BD%D0%BE-%D0%BE%D1%80%D0%B8%D0%B5%D0%BD%D1%82%D0%B8%D1%80%D0%BE%D0%B2%D0%B0%D0%BD%D0%BD%D0%BE%D0%B5_%D0%BF%D1%80%D0%BE%D0%B3%D1%80%D0%B0%D0%BC%D0%BC%D0%B8%D1%80%D0%BE%D0%B2%D0%B0%D0%BD%D0%B8%D0%B5)                                             | Могу применить               | Контракты репозиториев, доменные сущности                       | `TypingTrainer.Domain/Entities/`                                    |
|                            | SOLID                                                                   | [Web-Creator: Принципы SOLID](https://web-creator.ru/articles/solid)                                                                                                                                                                                                                                                                | Могу применить               | Разделение сервисов по единой ответственности               | `TypingTrainer.BLL/Services/`                                       |
|                            | Паттерны проектирования                           | [Refactoring Guru: Паттерны](https://refactoring.guru/ru/design-patterns)                                                                                                                                                                                                                                                           | Знаю                                  | Repository, Factory Method, Chain of Resp., FSM                                                      | `TypingTrainer.DAL/`, `WebApi/Middlewares/`                       |
|                            | Алгоритмы сортировок                                 | [Foxminded: Алгоритмы сортировки](https://foxminded.ua/ru/algoritmy-sortirovki/)                                                                                                                                                                                                                                         | Знаю                                  | `QuickSort<T>` (Dutch National Flag 3-way partition)                                               | `TypingTrainer.BLL/Services/AlgorithmService.cs`                    |
|                            | Структуры данных                                         | [Яндекс Практикум: 10 структур данных](https://practicum.yandex.ru/blog/10-osnovnyh-struktur-dannyh/)                                                                                                                                                                                                          | Могу применить               | Префиксное дерево Trie, `ConcurrentQueue`, Матрица DP                       | `WebApi/Services/AlgorithmService.cs`                               |
|                            | DRY, KISS, YAGNI                                                        | [Habr: DRY, KISS, YAGNI (Итэлма)](https://habr.com/ru/companies/itelma/articles/546372/)                                                                                                                                                                                                                                              | Могу применить               | `ApiResponse<T>`, Vanilla JS SPA без фреймворков                                     | `WebApi/Common/`, `wwwroot/`                                      |
| **Блок 2**       | HTTP методы запроса                                        | [MDN Web Docs: HTTP Methods](https://developer.mozilla.org/ru/docs/Web/HTTP/Reference/Methods)                                                                                                                                                                                                                                              | **Слышал**                    | REST Minimal API (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`)                                 | `WebApi/Endpoints/`                                                 |
|                            | Коды состояния ответа                                | [MDN Web Docs: HTTP Status Codes](https://developer.mozilla.org/ru/docs/Web/HTTP/Reference/Status)                                                                                                                                                                                                                                          | **Нужно изучить**       | Семантические ответы 200, 201, 202, 400, 401, 403, 404, 409, 429, 500             | `WebApi/Endpoints/`, `Middlewares/`                               |
|                            | **HTTPS**                                                         | [Wikipedia: Протокол HTTPS](https://ru.wikipedia.org/wiki/HTTPS)                                                                                                                                                                                                                                                                    | **Нужно изучить**       | TLS 1.3, Kestrel HTTPS endpoints, сертификаты X.509, HSTS                                 | `WebApi/Program.cs`, `launchSettings.json`                        |
| **Блок 3**       | Работа с ветвлением                                    | [Pro Git: Основы ветвления и слияния](https://git-scm.com/book/ru/v2/%D0%92%D0%B5%D1%82%D0%B2%D0%BB%D0%B5%D0%BD%D0%B8%D0%B5-%D0%B2-Git-%D0%9E%D1%81%D0%BD%D0%BE%D0%B2%D1%8B-%D0%B2%D0%B5%D1%82%D0%B2%D0%BB%D0%B5%D0%BD%D0%B8%D1%8F-%D0%B8-%D1%81%D0%BB%D0%B8%D1%8F%D0%BD%D0%B8%D1%8F)                                | Могу применить               | Ветки `master` (Web) и `desktop-ado-net` (WPF)                                             | `.git/`                                                             |
|                            | Работа с коммитами                                      | [Pro Git: Запись изменений в репозиторий](https://git-scm.com/book/ru/v2/%D0%9E%D1%81%D0%BD%D0%BE%D0%B2%D1%8B-Git-%D0%97%D0%B0%D0%BF%D0%B8%D1%81%D1%8C-%D0%B8%D0%B7%D0%BC%D0%B5%D0%BD%D0%B5%D0%BD%D0%B8%D0%B9-%D0%B2-%D1%80%D0%B5%D0%BF%D0%BE%D0%B7%D0%B8%D1%82%D0%BE%D1%80%D0%B8%D0%B9)                         | Могу применить               | Атомарные коммиты по этапам КТ1, КТ2, КТ3.1                            | `.git/logs/`                                                        |
|                            | Работа с удаленным репозиторием             | [Pro Git: Работа с удаленными репозиториями](https://git-scm.com/book/ru/v2/%D0%9E%D1%81%D0%BD%D0%BE%D0%B2%D1%8B-Git-%D0%A0%D0%B0%D0%B1%D0%BE%D1%82%D0%B0-%D1%81-%D1%83%D0%B4%D0%B0%D0%BB%D1%91%D0%BD%D0%BD%D1%8B%D0%BC%D0%B8-%D1%80%D0%B5%D0%BF%D0%BE%D0%B7%D0%B8%D1%82%D0%BE%D1%80%D0%B8%D1%8F%D0%BC%D0%B8) | Могу применить               | Связка с GitHub origin (`GarN0x`)                                                           | `.git/config`                                                       |
| **Блок 4**       | Типы данных C#                                                | [Metanit: Типы данных C#](https://metanit.com/sharp/tutorial/2.1.php)                                                                                                                                                                                                                                                             | Могу применить               | Value vs Reference Types, records, enums, structs                                                    | `TypingTrainer.Domain/`                                             |
|                            | Классы, интерфейсы, абстрактные классы | [Metanit: Классы и интерфейсы](https://metanit.com/sharp/tutorial/3.1.php)                                                                                                                                                                                                                                                 | Знаю                                  | Интерфейсы `IUserRepository`, `IAuthService`                                           | `TypingTrainer.DAL/`, `BLL/`                                      |
|                            | Циклы и ветвления                                        | [Metanit: Циклы и ветвления](https://metanit.com/sharp/tutorial/2.24.php)                                                                                                                                                                                                                                                    | Могу применить               | Pattern matching switch в обработке ошибок                                           | `WebApi/Middlewares/ExceptionHandlingMiddleware.cs`                 |
|                            | Работа со строками                                      | [Metanit: Строки в C#](https://metanit.com/sharp/tutorial/7.1.php)                                                                                                                                                                                                                                                                   | Могу применить               | `StringBuilder`, интерполяция, `ReadOnlySpan<char>`                                  | `BLL/Services/MetricsCalculator.cs`                                 |
|                            | **Коллекции**                                            | [Metanit: Коллекции в .NET](https://metanit.com/sharp/tutorial/4.5.php)                                                                                                                                                                                                                                                           | **Нужно изучить**       | `List<T>`, `Dictionary`, `ConcurrentDictionary`, `DataTable`                                 | `WebApi/Services/VerificationCodeStore.cs`                          |
|                            | **Обработка исключений**                       | [Metanit: Обработка исключений](https://metanit.com/sharp/tutorial/2.14.php)                                                                                                                                                                                                                                             | **Слышал**                    | Доменные исключения, фильтры `when`, `try-catch`                        | `Domain/Exceptions/`, `Middlewares/`                              |
|                            | **Generics (Обобщения)**                                 | [Metanit: Обобщения (Generics)](https://metanit.com/sharp/tutorial/3.12.php)                                                                                                                                                                                                                                                       | **Нужно изучить**       | `ApiResponse<T>`, `PagedResult<T>`, `QuickSort<T>`                                             | `WebApi/Common/`, `Services/AlgorithmService.cs`                  |
|                            | **Многопоточное программирование**   | [Metanit: Многопоточность в C#](https://metanit.com/sharp/tutorial/11.1.php)                                                                                                                                                                                                                                                | **Нужно изучить**       | `SemaphoreSlim`, `lock`, `Channel<T>`, `PeriodicTimer`                                       | `Endpoints/LeaderboardEndpoints.cs`, `BackgroundServices/`        |
|                            | **Асинхронное программирование**       | [Metanit: async и await](https://metanit.com/sharp/tutorial/13.3.php)                                                                                                                                                                                                                                                                      | **Слышал**                    | `async`/`await`, `Task`, `ValueTask`, `IAsyncEnumerable`                                   | Во всех асинхронных методах DAL/BLL/API       |
|                            | **LINQ**                                                          | [Metanit: Введение в LINQ](https://metanit.com/sharp/tutorial/15.1.php)                                                                                                                                                                                                                                                            | **Слышал**                    | `Where`, `Select`, `OrderBy`, `GroupBy`, расчет P90/P95                                | `WebApi/Endpoints/AnalyticsEndpoints.cs`                            |
| **Блок 5**       | ASP.NET: Начало работы                                      | [Metanit ASP.NET 6: Начало работы](https://metanit.com/sharp/aspnet6/1.1.php)                                                                                                                                                                                                                                                   | **Нужно изучить**       | `WebApplication.CreateBuilder`, Kestrel, Minimal API                                               | `WebApi/Program.cs`                                                 |
|                            | Request pipeline                                                        | [Metanit ASP.NET 6: Request pipeline](https://metanit.com/sharp/aspnet6/2.2.php)                                                                                                                                                                                                                                                            | **Нужно изучить**       | Порядок конвейера Middlewares в `Program.cs`                                      | `WebApi/Program.cs`                                                 |
|                            | Middlewares                                                             | [Metanit ASP.NET 6: Middlewares](https://metanit.com/sharp/aspnet6/2.3.php)                                                                                                                                                                                                                                                                 | **Нужно изучить**       | `ExceptionHandling`, `RequestLogging`, `RateLimiting`                                          | `WebApi/Middlewares/`                                               |
|                            | DI и жизненные циклы                                     | [Metanit ASP.NET 6: Dependency Injection](https://metanit.com/sharp/aspnet6/4.1.php)                                                                                                                                                                                                                                                        | **Нужно изучить**       | `AddScoped`, `AddSingleton`, `IServiceScopeFactory`                                            | `WebApi/Program.cs`, `BackgroundServices/`                        |
| **Блок 6**       | Построение схемы баз данных                     | [Foxminded: Схемы базы данных](https://foxminded.ua/ru/skhemy-bazy-dannyh/)                                                                                                                                                                                                                                                  | Могу применить               | 3NF, первичные и внешние ключи, `ON DELETE CASCADE`                          | `database/02_create_tables.sql`                                     |
|                            | Язык SQL                                                            | [Habr: Полное руководство по SQL](https://habr.com/ru/articles/564390/)                                                                                                                                                                                                                                                  | Могу применить               | DDL, DML, DQL, TCL; процедуры, представления, агрегаты                 | `database/04_views_and_procedures.sql`                              |
|                            | **Транзакции & ACID**                                   | [СберТех Platform V: Управление транзакциями](https://platformv.sbertech.ru/blog/upravlenie-tranzakcziyami-v-bazah-dannyh)                                                                                                                                                                                     | **Знаю (углубленно)** | `SqlTransaction` в C#, `SET XACT_ABORT ON` в T-SQL, BCP                                        | `DAL/Repositories/UserRepository.cs`, `TypingResultRepository.cs` |
| **Практика** | Remove Duplicates from Sorted Array                                     | [LeetCode #26](https://leetcode.com/problems/remove-duplicates-from-sorted-array/description/?envType=problem-list-v2&envId=array)                                                                                                                                                                                                          | Не выполнено                   | Алгоритм двух указателей ($O(N)$ время, $O(1)$ память)          | Глава 7.3 данного руководства                  |
|                            | Linked List Cycle                                                       | [LeetCode #141](https://leetcode.com/problems/linked-list-cycle/description/?envType=problem-list-v2&envId=hash-table)                                                                                                                                                                                                                      | Не выполнено                   | Алгоритм Флойда «черепаха и заяц»                                       | Глава 7.3 данного руководства                  |
|                            | First Unique Character in a String                                      | [LeetCode #387](https://leetcode.com/problems/first-unique-character-in-a-string/description/?envType=problem-list-v2&envId=string)                                                                                                                                                                                                         | Не выполнено                   | Частотный массив символов за два прохода ($O(N)$)               | Глава 7.3 данного руководства                  |
|                            | Climbing Stairs                                                         | [LeetCode #70](https://leetcode.com/problems/climbing-stairs/description/?envType=problem-list-v2&envId=dynamic-programming)                                                                                                                                                                                                                | Не выполнено                   | Динамическое программирование Фибоначчи ($O(1)$ память) | Глава 7.3 данного руководства                  |
|                            | Maximal Rectangle                                                       | [LeetCode #85](https://leetcode.com/problems/maximal-rectangle/description/)                                                                                                                                                                                                                                                                | Не выполнено                   | Гистограмма + монотонный стек ($O(N \times M)$)                           | Глава 7.3 данного руководства                  |

---

## 2. Блок 2: Сети, HTTP и глубокое погружение в HTTPS

> **Статьи роадмапа**:
>
> - [MDN Web Docs: Методы HTTP-запроса](https://developer.mozilla.org/ru/docs/Web/HTTP/Reference/Methods)
> - [MDN Web Docs: Коды состояния ответа HTTP](https://developer.mozilla.org/ru/docs/Web/HTTP/Reference/Status)
> - [Wikipedia: Протокол HTTPS](https://ru.wikipedia.org/wiki/HTTPS)

### 2.1. Сетевая модель и протокол HTTP по спецификации MDN

Протокол **HTTP (HyperText Transfer Protocol)** — прикладной протокол клиент-серверного взаимодействия без сохранения состояния (**Stateless**), работающий поверх надежного транспортного протокола **TCP (Transmission Control Protocol)**.

#### Свойства HTTP-методов по спецификации MDN Web Docs:

В соответствии со спецификацией RFC 9110 и статьей MDN, методы классифицируются по трем фундаментальным характеристикам:

1. **Безопасность (Safe)**: Метод считается безопасным, если он предназначен исключительно для чтения информации и ни при каких обстоятельствах не изменяет состояние данных на сервере.
   * *Методы*: `GET`, `HEAD`, `OPTIONS`. Браузеры могут свободно кэшировать и предзагружать (prefetch) такие запросы.
2. **Идемпотентность (Idempotent)**: Метод называется идемпотентным, если многократное выполнение идентичного запроса приводит к точно такому же состоянию сервера, как и однократное ($f(f(x)) = f(x)$).
   * *Методы*: `GET`, `HEAD`, `PUT`, `DELETE`, `OPTIONS`.
   * *Пример*: Вызов `DELETE /api/users/5` удаляет запись. Повторные 10 вызовов не удалят других пользователей — база останется в том же состоянии.
   * *Не идемпотентный метод*: `POST`. Отправка 5 одинаковых `POST /api/sessions` приведет к созданию 5 новых строк в базе данных!
3. **Кэшируемость (Cacheable)**: Ответ сервера может быть сохранен браузером или промежуточным прокси для повторного использования (`GET`, `HEAD`).

#### Использование методов в коде TypingTrainer:

| Метод       | Безопасен? | Идемпотентен? | Назначение в проекте                                                                        | Пример в коде Minimal API                 |
| ---------------- | ------------------- | ------------------------- | ------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------- |
| **GET**    | Да                | Да                      | Получение списка словарей, таблицы лидеров, истории тестов  | `app.MapGet("/api/dictionaries", ...)`             |
| **POST**   | Нет              | Нет                    | Создание сессии печати, регистрация, постановка телеметрии | `app.MapPost("/api/sessions", ...)`                |
| **PUT**    | Нет              | Да                      | Полное обновление статуса словаря или роли пользователя      | `app.MapPut("/api/dictionaries/{id}/status", ...)` |
| **PATCH**  | Нет              | Нет/Да               | Частичное обновление настроек темы и звука пользователя      | `app.MapPatch("/api/users/{id}/settings", ...)`    |
| **DELETE** | Нет              | Да                      | Удаление учетной записи пользователя администратором          | `app.MapDelete("/api/users/{id}", ...)`            |

---

### 2.2. Коды состояния ответа (HTTP Status Codes) по классификации MDN

MDN разделяет коды ответов на 5 категорий. В проекте реализована семантически безупречная схема отдачи статусов:

```mermaid
flowchart TD
    Req[Входящий HTTP-запрос клиента] --> MW{Rate Limiting Middleware}
    MW -- Превышен лимит запросов --> C429["429 Too Many Requests (Retry-After: 60)"]
    MW -- Лимит не превышен --> Router{Minimal API Endpoint}
  
    Router -- Валидация входных полей не прошла --> C400["400 Bad Request (ValidationException)"]
    Router -- Неверный логин или пароль --> C401["401 Unauthorized (AuthenticationException)"]
    Router -- Попытка изменить системного admin --> C403["403 Forbidden"]
    Router -- Запрашиваемый ID не найден --> C404["404 Not Found (EntityNotFoundException)"]
    Router -- Дубликат логина или Email в базе --> C409["409 Conflict (InvalidOperationException)"]
  
    Router -- Чтение данных успешно --> C200["200 OK"]
    Router -- Сессия создана в БД --> C201["201 Created (Location: /api/sessions/id)"]
    Router -- Телеметрия принята в фоновую очередь --> C202["202 Accepted (In-Memory Queue)"]
  
    Router -- Непредвиденный сбой SQL/сервера --> C500["500 Internal Server Error (ProblemDetails)"]
```

#### Построчный разбор статусов в коде проекта:

1. **`201 Created` с заголовком `Location`** ([SessionEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/SessionEndpoints.cs#L27-L38)):

   ```csharp
   var newId = await resultRepo.SaveSessionResultAsync(sessionResult, ct);
   sessionResult.ResultId = newId;

   // По стандарту RFC при создании ресурса возвращается 201 Created и URI созданного объекта
   return Results.Created($"/api/sessions/{newId}", new
   {
       ResultId = newId,
       sessionResult.NetWpm,
       sessionResult.Accuracy
   });
   ```
2. **`202 Accepted` (Фоновая неблокирующая обработка)** ([SessionEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/SessionEndpoints.cs#L41-L53)):

   ```csharp
   // Массив телеметрии клавиш не пишется в БД синхронно, а сбрасывается в Channel<T>
   await telemetryQueue.EnqueueAsync(new TelemetryBatch(request.ResultId, request.Telemetry), ct);

   // 202 Accepted сообщает клиенту: запрос принят, но обработка еще не завершена
   return Results.Accepted(null, ApiResponse<object>.Ok(
       new { queued = true, count = request.Telemetry.Count }, 
       "Телеметрия принята для фоновой обработки."));
   ```
3. **`400 Bad Request` и `409 Conflict`** ([AuthEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/AuthEndpoints.cs#L28-L44)):

   ```csharp
   if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Username))
       return Results.BadRequest(ApiResponse<object>.Fail("Email и логин не могут быть пустыми."));

   var existingEmail = await userRepo.GetByEmailAsync(request.Email.Trim(), ct);
   if (existingEmail != null)
       // 409 Conflict указывает на нарушение уникального инварианта
       return Results.Conflict(ApiResponse<object>.Fail("Пользователь с такой электронной почтой уже зарегистрирован."));
   ```
4. **`403 Forbidden`** ([UserEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/UserEndpoints.cs#L79-L84)):

   ```csharp
   if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase))
   {
       // 403 Forbidden: сервер понял запрос, но категорически отказывает в его исполнении
       return Results.Json(
           ApiResponse<object>.Fail("Запрещено изменять роль системного администратора."), 
           statusCode: StatusCodes.Status403Forbidden);
   }
   ```
5. **`429 Too Many Requests` с заголовком `Retry-After`** ([RateLimitingMiddleware.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Middlewares/RateLimitingMiddleware.cs#L36-L45)):

   ```csharp
   context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
   context.Response.ContentType = "application/json; charset=utf-8";
   context.Response.Headers["Retry-After"] = "60"; // RFC 6585 требование
   ```

---

### 2.3. Фундаментальная теория HTTPS (по статье из Wikipedia)

Как отмечено в статье Wikipedia о HTTPS, исторически протокол был разработан компанией Netscape в 1994 году для браузера Netscape Navigator. HTTPS представляет собой надстройку протокола HTTP над криптографическими протоколами **SSL (Secure Sockets Layer)** и сменившим его современным **TLS (Transport Layer Security)**. По умолчанию HTTPS использует порт **443** (вместо порта 80).

#### Три вектора уязвимостей открытого HTTP:

1. **Прослушивание (Sniffing)**: Трафик передается в открытом виде (Plaintext). Пакетный анализатор (Wireshark) на любом промежуточном маршрутизаторе позволяет прочитать пароли и сессионные куки.
2. **Искажение данных (Tampering / Man-in-the-Middle — MitM)**: Промежуточный узел может подменить байты ответа (например, внедрить вредоносный JavaScript-код или рекламные баннеры).
3. **Подмена сервера (Spoofing)**: Отсутствие гарантии, что клиент установил связь с подлинным сервером `bank.com`, а не с фишинговым сервером мошенников.

#### Симметричное vs Асимметричное шифрование:

```
┌────────────────────────────────────────────────────────────────────────┐
│                   Асимметричное шифрование (RSA, ECDH)                 │
│  Публичный ключ (Public Key)  ──► Шифрование / Проверка подписи        │
│  Приватный ключ (Private Key) ──► Расшифрование / Создание подписи     │
│  Используется ТОЛЬКО на этапе Handshake для безопасного обмена ключами │
└───────────────────────────────────┬────────────────────────────────────┘
                                    │ Вырабатывает общий Master Secret
┌───────────────────────────────────▼────────────────────────────────────┐
│                  Симметричное шифрование (AES-256-GCM)                 │
│  Один общий секретный сессионный ключ для Клиента и Сервера            │
│  Аппаратно ускоряется CPU (AES-NI). Шифрует весь полезный HTTP-трафик! │
└────────────────────────────────────────────────────────────────────────┘
```

---

### 2.4. Пошаговый TLS 1.3 Handshake и сертификаты X.509

В соответствии со стандартом **TLS 1.3 (RFC 8446)**, рукопожатие оптимизировано до **1 RTT**:

```mermaid
sequenceDiagram
    autonumber
    actor Client as Браузер Клиента
    participant Server as Kestrel Server (TypingTrainer)

    Note over Client, Server: Фаза 1: Согласование параметров и обмен ключами Диффи-Хеллмана
    Client->>Server: ClientHello (TLS 1.3, Cipher Suites, ClientRandom, KeyShare: g^a mod p)
  
    Note over Server: Сервер генерирует приватный экспонент b и вычисляет g^b mod p
    Server->>Client: ServerHello (Selected Cipher: TLS_AES_256_GCM_SHA384, KeyShare: g^b mod p)
  
    Note over Client, Server: Обе стороны независимо вычисляют симметричный сессионный ключ g^(ab) mod p!
  
    Note over Server: Сервер шифрует последующие сообщения общим сессионным ключом:
    Server->>Client: {EncryptedExtensions}
    Server->>Client: {Certificate: Сертификат X.509 сервера}
    Server->>Client: {CertificateVerify: Цифровая подпись сервера закрытым ключом}
    Server->>Client: {Finished: MAC-хэш диалога рукопожатия}

    Note over Client: Клиент валидирует цепочку X.509 до доверенного Root CA в ОС
    Client->>Server: {Finished}

    Note over Client, Server: Защищенный туннель установлен! Симметричное шифрование AES-GCM:
    Client->>Server: HTTP POST /api/sessions (Зашифровано)
    Server->>Client: HTTP 201 Created (Зашифровано)
```

#### Сертификаты X.509 и PKI (Public Key Infrastructure):

Цифровой сертификат связывает доменное имя сервера с его открытым ключом. Он подписывается закрытым ключом доверенного **Центра Сертификации (Certificate Authority — CA)**. Браузер проверяет цепочку:

$$
\text{Сертификат сайта} \rightarrow \text{Intermediate CA} \rightarrow \text{Root CA в хранилище ОС}
$$

---

### 2.5. Конфигурация HTTPS и Kestrel в ASP.NET Core

В файле [launchSettings.json](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Properties/launchSettings.json) заданы адреса привязки Kestrel:

```json
{
  "applicationUrl": "https://localhost:5001;http://localhost:5000"
}
```

* **Генерация сертификата разработки**: Команда `dotnet dev-certs https --trust` генерирует самоподписанный X.509 сертификат и импортирует его в доверенное системное хранилище Windows.
* **Редирект на HTTPS**: Вызов `app.UseHttpsRedirection()` возвращает статус `307 Temporary Redirect` на порт 5001.
* **HSTS (HTTP Strict Transport Security)**: Вызов `app.UseHsts()` отправляет заголовок `Strict-Transport-Security: max-age=31536000; includeSubDomains`, запрещая браузеру обращаться к сайту по незащищенному каналу.

---

## 3. Блок 6: СУБД, Транзакции и свойства ACID

> **Статьи роадмапа**:
>
> - [Foxminded: Схемы базы данных](https://foxminded.ua/ru/skhemy-bazy-dannyh/)
> - [Habr: Полное руководство по SQL](https://habr.com/ru/articles/564390/)
> - [Блог СберТех Platform V: Управление транзакциями в базах данных](https://platformv.sbertech.ru/blog/upravlenie-tranzakcziyami-v-bazah-dannyh)

### 3.1. Реляционная модель и схема БД (по статье Foxminded)

В статье Foxminded подчеркивается разделение на **концептуальную, логическую и физическую схемы**, а также необходимость нормализации для исключения аномалий модификации данных.

База данных `TypingTrainerDb` спроектирована в **3NF (Третьей нормальной форме)**:

1. **1NF**: Все атрибуты атомарны, отсутствуют повторяющиеся группы.
2. **2NF**: Выполнена 1NF, и каждый неключевой атрибут функционально полно зависит от первичного ключа.
3. **3NF**: Выполнена 2NF, и отсутствуют транзитивные зависимости неключевых атрибутов.

Каскадные внешние ключи (`ON DELETE CASCADE`) гарантируют ссылочную целостность: при удалении пользователя SQL Server автоматически удаляет связанные строки в таблицах `UserRoles`, `UserSettings`, `TypingResults` и `KeystrokeTelemetry`.

---

### 3.2. Синтаксис и возможности языка SQL (по статье Habr 564390)

Как классифицирует статья на Habr, язык SQL делится на 5 функциональных подмножеств, каждое из которых нашло отражение в скриптах проекта:

1. **DDL (Data Definition Language)**: `CREATE TABLE`, `ALTER TABLE`, `DROP`, индексы `CREATE UNIQUE INDEX UX_Users_Username` ([02_create_tables.sql](file:///d:/Учёба/СУБД/курсач/database/02_create_tables.sql)).
2. **DML (Data Manipulation Language)**: `INSERT INTO`, `UPDATE`, `DELETE` ([UserRepository.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.DAL/Repositories/UserRepository.cs#L151)).
3. **DQL (Data Query Language)**: `SELECT`, многотабличные соединения `INNER JOIN`, `LEFT JOIN`, группировки `GROUP BY` и представления `CREATE VIEW dbo.vw_UserLeaderboard` ([04_views_and_procedures.sql](file:///d:/Учёба/СУБД/курсач/database/04_views_and_procedures.sql#L10)).
4. **TCL (Transaction Control Language)**: `BEGIN TRANSACTION`, `COMMIT`, `ROLLBACK`, `SET XACT_ABORT ON`.
5. **DCL (Data Control Language)**: Управление правами доступа пользователей к схеме базы.

---

### 3.3. Теория транзакций и ACID в корпоративных СУБД (по статье СберТех Platform V)

Статья СберТех Platform V раскрывает транзакционные механизмы промышленного уровня, необходимые для надежных бэкенд-систем:

* **Atomicity (Атомарность)**: Транзакция неделима. Реализуется ведением журнала отката (**Undo Log**). Если транзакция прерывается, СУБД считывает Undo Log в обратном порядке и восстанавливает старые значения строк.
* **Consistency (Согласованность)**: Инварианты данных соблюдаются до и после фиксации. Защищено ограничениями целостности `CHECK`, `FOREIGN KEY`, `NOT NULL`.
* **Isolation (Изолированность)**: Параллельные транзакции не должны видеть промежуточных состояний друг друга. Достигается протоколами блокировок (2-Phase Locking — 2PL) или многоверсионностью (MVCC).
* **Durability (Долговечность)**: Гарантия сохранения данных после команды `COMMIT`. Основана на алгоритме **ARIES** и механизме **Write-Ahead Logging (WAL)**: любые модификации страниц сначала сбрасываются на диск в журнал транзакций `TypingTrainerDb_log.ldf`, и только затем страница объявляется зафиксированной.

---

### 3.4. Аномалии параллелизма и 5 уровней изоляции

Статья СберТех выделяет 4 ключевые аномалии параллельного доступа:

1. **Потерянное обновление (Lost Update)**: Транзакции $T_1$ и $T_2$ одновременно читают строку и перезаписывают её. Запись $T_1$ бесследно затирается записью $T_2$.
2. **Грязное чтение (Dirty Read)**: $T_2$ считывает данные, измененные $T_1$, до того, как $T_1$ сделала `COMMIT`. Если $T_1$ выполнит `ROLLBACK`, данные окажутся ложными.
3. **Неповторяющееся чтение (Non-repeatable Read)**: $T_1$ читает строку. $T_2$ изменяет эту строку и фиксирует коммит. Повторное чтение $T_1$ видит другие данные.
4. **Фантомное чтение (Phantom Read)**: $T_1$ считывает набор строк по предикату `WHERE GrossWpm > 100`. $T_2$ вставляет новую строку, удовлетворяющую условию. Повторный запрос $T_1$ возвращает дополнительную строку-фантом.

#### Стандарты уровней изоляции ANSI SQL:

* **Read Uncommitted**: Минимальная изоляция, чтение без Shared-блокировок (`NOLOCK`). Допускает грязное чтение.
* **Read Committed** *(Дефолт в MS SQL и проекте TypingTrainer)*: Предотвращает грязное чтение. Блокировки на чтение отпускаются сразу после прочтения строки.
* **Repeatable Read**: Предотвращает не повторяющееся чтение. Блокировки на чтение удерживаются до завершения всей транзакции.
* **Serializable**: Предотвращает фантомы с помощью блокировок диапазонов ключей (Key-Range Locks).
* **Snapshot**: Предотвращает все аномалии без взаимных блокировок за счет версионирования строк в системной базе `tempdb`.

---

### 3.5. Транзакции в ADO.NET: Разбор `UserRepository.cs`

Рассмотрим реализацию транзакции регистрации пользователя в файле [UserRepository.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.DAL/Repositories/UserRepository.cs#L144-L200):

```csharp
public async Task<int> CreateUserWithRoleAndSettingsAsync(
    User user, 
    string roleName, 
    CancellationToken cancellationToken = default)
{
    // 1. Извлекаем открытое TCP-соединение из пула подключений
    await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
  
    // 2. Открываем транзакцию ADO.NET с уровнем ReadCommitted
    await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
        IsolationLevel.ReadCommitted, cancellationToken);

    try
    {
        // 3. Шаг 1: Вставка в dbo.Users и возврат сгенерированного SCOPE_IDENTITY()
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

        // 4. Шаг 2: Привязка роли в связующей таблице dbo.UserRoles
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

        // 5. Шаг 3: Создание начальных настроек в dbo.UserSettings
        const string insertSettingsSql = @"
            INSERT INTO dbo.UserSettings (UserId, Theme, FontSize, SoundEnabled, ShowHands, ShowSpeedGraph, UpdatedAt)
            VALUES (@UserId, N'Dark', 24, 1, 1, 1, SYSDATETIME());";

        await using (var cmdSettings = new SqlCommand(insertSettingsSql, connection, transaction))
        {
            cmdSettings.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = newUserId });
            await cmdSettings.ExecuteNonQueryAsync(cancellationToken);
        }

        // 6. Все 3 шага завершены успешно — фиксируем изменения на диск в WAL!
        await transaction.CommitAsync(cancellationToken);
        user.UserId = newUserId;
        return newUserId;
    }
    catch (Exception ex)
    {
        // 7. При ЛЮБОЙ ошибке полностью откатываем все вставки назад
        await transaction.RollbackAsync(cancellationToken);
        throw new DatabaseAccessException("Ошибка транзакции при регистрации нового пользователя.", ex);
    }
}
```

---

### 3.6. Транзакции в T-SQL: `SET XACT_ABORT ON` в `sp_SaveTypingSession`

В файле [04_views_and_procedures.sql](file:///d:/Учёба/СУБД/курсач/database/04_views_and_procedures.sql#L55-L98) хранимая процедура управляет транзакцией на уровне ядра СУБД:

```sql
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
    SET XACT_ABORT ON; -- При первой же ошибке прерывает пакет и делает автоматический ROLLBACK
  
    BEGIN TRANSACTION;
  
    INSERT INTO dbo.TypingResults (
        UserId, DictionaryId, GrossWpm, NetWpm, Cpm, Accuracy, ErrorCount, DurationSeconds, CreatedAt
    )
    VALUES (
        @UserId, @DictionaryId, @GrossWpm, @NetWpm, @Cpm, @Accuracy, @ErrorCount, @DurationSeconds, SYSDATETIME()
    );
  
    SET @NewResultId = SCOPE_IDENTITY();
  
    COMMIT TRANSACTION;
END;
```

---

### 3.7. Пакетная потоковая вставка `SqlBulkCopy` (BCP)

В файле [TypingResultRepository.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.DAL/Repositories/TypingResultRepository.cs#L55-L115) посимвольная телеметрия теста (сотни нажатий) загружается не отдельными `INSERT`, а единым бинарным потоком TDS:

```csharp
await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
using var bulkCopy = new SqlBulkCopy(connection)
{
    DestinationTableName = "dbo.KeystrokeTelemetry",
    BatchSize = 1000,
    BulkCopyTimeout = 30
};

// Явный маппинг колонок DataTable и физических столбцов таблицы SQL Server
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
```

---

## 4. Блок 4: Платформа C# — Разбор тем по статьям Metanit

> **Статьи роадмапа**:
>
> - [Metanit: Типы данных C#](https://metanit.com/sharp/tutorial/2.1.php)
> - [Metanit: Классы, объекты и интерфейсы](https://metanit.com/sharp/tutorial/3.1.php)
> - [Metanit: Циклы и ветвления](https://metanit.com/sharp/tutorial/2.24.php)
> - [Metanit: Строки в C#](https://metanit.com/sharp/tutorial/7.1.php)
> - [Metanit: Коллекции в .NET](https://metanit.com/sharp/tutorial/4.5.php)
> - [Metanit: Обработка исключений](https://metanit.com/sharp/tutorial/2.14.php)
> - [Metanit: Обобщения (Generics)](https://metanit.com/sharp/tutorial/3.12.php)
> - [Metanit: Многопоточное программирование](https://metanit.com/sharp/tutorial/11.1.php)
> - [Metanit: Асинхронное программирование (async/await)](https://metanit.com/sharp/tutorial/13.3.php)
> - [Metanit: Руководство по LINQ](https://metanit.com/sharp/tutorial/15.1.php)

### 4.1. Асинхронное программирование (по статье Metanit 13.3)

Как разъясняет Metanit 13.3, модификатор `async` и оператор `await` предназначены для создания неблокирующего кода.

#### Почему асинхронный ввод-вывод НЕ создает новый поток?

При синхронном чтении поток `Thread` переходит в состояние ожидания (блокируется), удерживая 1 МБ памяти стека и расходуя системные дескрипторы.
При асинхронном вызове `await connection.OpenAsync()` среда CLR задействует механизм ядра Windows — **порты завершения ввода-вывода (I/O Completion Ports — IOCP)**. Поток C# освобождается и возвращается в `ThreadPool`. Когда сетевой пакет возвращается от SQL Server, сетевая карта инициирует аппаратное прерывание, и любой свободный поток из пула подхватывает продолжение метода!

#### Развертывание в конечный автомат `IAsyncStateMachine`:

Компилятор C# преобразует асинхронный метод в структуру-автомат состояний:

* До первого `await` метод выполняется синхронно в вызывающем потоке.
* В точке `await` генерируется вызов ожидания и метод возвращает объект `Task`/`ValueTask`.
* После завершения ввода-вывода метод `MoveNext()` машины состояний восстанавливает контекст и продолжает исполнение.

#### `Task` vs `ValueTask`:

* `Task` — ссылочный класс. Всегда аллоцирует память в куче.
* `ValueTask` — структура. Если асинхронная операция завершилась немедленно (например, в буфере очереди `Channel<T>` было свободное место), `ValueTask` не производит ни единой аллокации в куче ([TelemetryChannelQueue.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Services/TelemetryChannelQueue.cs#L21)):

```csharp
public ValueTask EnqueueAsync(TelemetryBatch batch, CancellationToken cancellationToken = default)
{
    return _channel.Writer.WriteAsync(batch, cancellationToken);
}
```

---

### 4.2. Многопоточное программирование (по статье Metanit 11.1)

Metanit 11.1 детально рассматривает организацию потоков и средства синхронизации.

#### Синхронизация в коде проекта:

1. **`lock` (на базе `System.Threading.Monitor`)**:
   В [RateLimitingMiddleware.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Middlewares/RateLimitingMiddleware.cs#L32-L48) защищает список временных меток запросов:
   ```csharp
   var timestamps = _requestLogs.GetOrAdd(key, _ => new List<DateTime>());
   lock (timestamps) // Только 1 поток единовременно заходит в критическую секцию
   {
       timestamps.RemoveAll(t => (now - t).TotalSeconds > 60);
       if (timestamps.Count >= limit) { /* 429 Too Many Requests */ }
       timestamps.Add(now);
   }
   ```
2. **`SemaphoreSlim` (Асинхронное ограничение параллелизма)**:
   В [LeaderboardEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/LeaderboardEndpoints.cs#L12) ограничивает одновременную выгрузку тяжелых отчетов Excel до 2 потоков:
   ```csharp
   private static readonly SemaphoreSlim ExcelExportSemaphore = new(2, 2);

   await ExcelExportSemaphore.WaitAsync(ct); // Не блокирует поток ОС!
   try
   {
       await excelReportService.ExportLeaderboardToExcelAsync(list, tempPath);
   }
   finally
   {
       ExcelExportSemaphore.Release(); // Гарантированное освобождение слота
   }
   ```
3. **`Channel<T>` (Паттерн Producer-Consumer)**:
   В [TelemetryChannelQueue.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Services/TelemetryChannelQueue.cs#L18) создается ограниченный канал `Channel.CreateBounded<TelemetryBatch>(capacity: 500)`, исключающий переполнение оперативной памяти.

---

### 4.3. Обобщения (Generics) (по статье Metanit 3.12)

Как объясняет Metanit 3.12, Generics устраняют накладные расходы **упаковки/распаковки (boxing/unboxing)** и обеспечивают строгую проверку типов во время компиляции.

* **Обобщенный ответ API** [`ApiResponse<T>`](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Common/ApiResponse.cs):
  ```csharp
  public class ApiResponse<T>
  {
      public bool Success { get; set; }
      public string? Message { get; set; }
      public T? Data { get; set; }
      public static ApiResponse<T> Ok(T data, string? message = null) =>
          new() { Success = true, Data = data, Message = message };
  }
  ```
* **Обобщенная сортировка `QuickSort<T>` с ограничением `IComparer<T>`**:
  ```csharp
  public void QuickSort<T>(IList<T> items, IComparer<T> comparer)
  ```

---

### 4.4. Коллекции в .NET (по статье Metanit 4.5)

Metanit 4.5 приводит иерархию коллекций:
`IEnumerable<T>` $\rightarrow$ `ICollection<T>` $\rightarrow$ `IList<T>`.

* **`List<T>`**: Динамический массив. При превышении `Capacity` выделяется новый массив размера $Capacity \times 2$. Доступ по индексу — $O(1)$.
* **`Dictionary<TKey, TValue>`**: Хэш-таблица. Вычисляет $hash = key.GetHashCode()$, маппит на бакеты, коллизии разрешает методом связных цепочек. Поиск и вставка в среднем — $O(1)$.
* **`ConcurrentDictionary<TKey, TValue>`** ([VerificationCodeStore.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Services/VerificationCodeStore.cs#L7)): Разбит на независимые сегменты (Lock Striping). Чтение (`TryGetValue`) происходит **полностью без блокировок (lock-free)**!
* **Префиксное дерево `Trie`** ([AlgorithmService.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Services/AlgorithmService.cs#L8-L15)): Поиск слов по префиксу за $O(L)$, где $L$ — длина префикса.

---

### 4.5. Иерархия и обработка исключений (по статье Metanit 2.14)

Статья Metanit 2.14 описывает блоки `try-catch-finally`, свойства класса `System.Exception` (`Message`, `StackTrace`, `InnerException`) и фильтры исключений `when`.

В проекте создана собственная доменная иерархия ([TypingTrainerException.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.Domain/Exceptions/TypingTrainerException.cs)):

* `ValidationException` (HTTP 400);
* `AuthenticationException` (HTTP 401);
* `EntityNotFoundException` (HTTP 404);
* `DatabaseAccessException` (HTTP 500).

---

### 4.6. Технология LINQ (по статье Metanit 15.1)

Metanit 15.1 подчеркивает разницу между **отложенным (Deferred)** выполнением (`Where`, `Select`) и **немедленным (Immediate)** вычислением (`ToList`, `Average`, `Count`).

В файле [AnalyticsEndpoints.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Endpoints/AnalyticsEndpoints.cs#L33-L75) с помощью LINQ вычисляются 90-й и 95-й перцентили скорости печати и группировка по корзинам:

```csharp
var wpmValues = leaderboard.Select(e => e.BestNetWpm).Where(w => w > 0).OrderBy(w => w).ToList();
var p90 = wpmValues[(int)Math.Ceiling(wpmValues.Count * 0.90) - 1];
var distribution = wpmValues.GroupBy(w => (int)(w / 10) * 10).Select(g => new { range = $"{g.Key}-{g.Key + 9} WPM", count = g.Count() }).ToList();
```

---

## 5. Блок 5: Архитектура ASP.NET Core по статьям Metanit ASP.NET 6

> **Статьи роадмапа**:
>
> - [Metanit ASP.NET 6: Введение и создание проекта](https://metanit.com/sharp/aspnet6/1.1.php)
> - [Metanit ASP.NET 6: Request pipeline](https://metanit.com/sharp/aspnet6/2.2.php)
> - [Metanit ASP.NET 6: Создание Middleware](https://metanit.com/sharp/aspnet6/2.3.php)
> - [Metanit ASP.NET 6: Dependency Injection](https://metanit.com/sharp/aspnet6/4.1.php)

### 5.1. Жизненный цикл хоста и Minimal API (по Metanit 1.1)

Статья Metanit 1.1 описывает современный паттерн инициализации ASP.NET Core:

1. `var builder = WebApplication.CreateBuilder(args);`
2. Регистрация служб в `builder.Services` (IoC-контейнер).
3. `var app = builder.Build();` — сборка пайплайна.
4. `app.Run();` — запуск веб-сервера Kestrel.

---

### 5.2. Конвейер обработки запросов (Request Pipeline) (по Metanit 2.2)

Запрос проходит через последовательность компонентов Middleware. Порядок регистрации в [`Program.cs`](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Program.cs#L89-L96) строго выверен:

```mermaid
flowchart LR
    Req[Входящий HTTP Request] --> M1[ExceptionHandlingMiddleware]
    M1 --> M2[RequestLoggingMiddleware]
    M2 --> M3[RateLimitingMiddleware]
    M3 --> M4[Cors & StaticFiles]
    M4 --> Endpoints[Minimal API Endpoints]
    Endpoints --> M4 --> M3 --> M2 --> M1 --> Resp[HTTP Response]
```

`ExceptionHandlingMiddleware` находится **снаружи всех остальных компонентов**, гарантируя перехват исключений из любого нижележащего слоя!

---

### 5.3. Создание Middlewares (по Metanit 2.3)

Каждый middleware-класс следует соглашению ASP.NET Core:

1. Конструктор принимает делегат следующего шага `RequestDelegate next`.
2. Метод `InvokeAsync(HttpContext context)` выполняет логику до и после вызова `_next(context)`.

В проекте созданы 3 специализированных Middleware:

* [`ExceptionHandlingMiddleware.cs`](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Middlewares/ExceptionHandlingMiddleware.cs) — централизованный глобальный перехват ошибок и формирование JSON.
* [`RequestLoggingMiddleware.cs`](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Middlewares/RequestLoggingMiddleware.cs) — измерение времени запроса с помощью `Stopwatch`.
* [`RateLimitingMiddleware.cs`](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Middlewares/RateLimitingMiddleware.cs) — скользящее окно запросов по IP (HTTP 429).

---

### 5.4. Внедрение зависимостей (DI) и жизненные циклы (по Metanit 4.1)

| Жизненный цикл | Метод регистрации | Создание экземпляра                        | Назначение в проекте                                                    |
| --------------------------- | --------------------------------- | ------------------------------------------------------------ | ----------------------------------------------------------------------------------------- |
| **Transient**         | `AddTransient<T>()`             | При каждом запросе из контейнера | Легковесные сервисы без состояния                           |
| **Scoped**            | `AddScoped<T>()`                | 1 раз на время HTTP-запроса                 | Репозитории `IUserRepository`, `ITypingResultRepository`, `IAuthService` |
| **Singleton**         | `AddSingleton<T>()`             | 1 раз при старте приложения            | `IDbConnectionFactory`, `IPasswordHasher`, `ITelemetryQueue`                        |

---

### 5.5. Опасность «Captive Dependency» и решение через `IServiceScopeFactory`

> [!CAUTION]
> **Captive Dependency (Плененная зависимость)** возникает, если внедрить `Scoped`-сервис в конструктор `Singleton`. `Scoped`-сервис оказывается захвачен навсегда, что приводит к утечкам памяти и сбоям многопоточности.

В [TelemetryBackgroundWorker.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/BackgroundServices/TelemetryBackgroundWorker.cs#L35-L38) эта проблема решена образцово:

```csharp
// Фоновый Singleton воркер внедряет фабрику IServiceScopeFactory:
using (var scope = _scopeFactory.CreateScope())
{
    // Безопасно разрешаем Scoped репозиторий в рамках созданной области:
    var repo = scope.ServiceProvider.GetRequiredService<ITypingResultRepository>();
    await repo.SaveKeystrokeTelemetryBulkAsync(batch.ResultId, batch.Telemetry, stoppingToken);
}
```

---

## 6. Сквозной путь запроса: Браузер → ASP.NET Core → ADO.NET → MS SQL Server

Ниже представлена детальная последовательность прохождения запроса на примере фиксации сессии печати:

```mermaid
sequenceDiagram
    autonumber
    actor User as Клиент (Vanilla JS SPA)
    participant Kestrel as Веб-сервер Kestrel
    participant Pipe as Конвейер Middlewares
    participant EP as Minimal API (SessionEndpoints)
    participant Repo as TypingResultRepository (DAL)
    participant Pool as ADO.NET Connection Pool
    participant SQL as MS SQL Server (TypingTrainerDb)
    participant Queue as TelemetryChannelQueue (Channel)
    participant Worker as TelemetryBackgroundWorker

    User->>Kestrel: 1. POST /api/sessions (JSON с показателями теста)
    Kestrel->>Pipe: 2. Формирование HttpContext
    Pipe->>Pipe: ExceptionHandling (try-catch) -> Logging (Stopwatch) -> RateLimit (IP)
    Pipe->>EP: 3. Маршрутизация и десериализация DTO TypingResult
    EP->>Repo: 4. SaveSessionResultAsync(sessionResult)
    Repo->>Pool: 5. CreateOpenConnectionAsync() -> получение сокета из пула
    Repo->>SQL: 6. EXEC dbo.sp_SaveTypingSession @UserId, @GrossWpm..., @NewResultId OUTPUT
    Note over SQL: SET XACT_ABORT ON -> BEGIN TRAN -> INSERT -> COMMIT WAL
    SQL-->>Repo: 7. Возврат @NewResultId = 42
    Repo->>Pool: 8. Освобождение сокета обратно в пул (await using)
    Repo-->>EP: newId = 42
    EP-->>User: 9. HTTP 201 Created (Location: /api/sessions/42)
  
    User->>EP: 10. POST /api/sessions/telemetry (ResultId: 42, 500 событий клавиш)
    EP->>Queue: 11. EnqueueAsync(batch) (постановка в Channel<T>)
    EP-->>User: 12. HTTP 202 Accepted (мгновенный возврат клиенту!)
    Queue-->>Worker: 13. DequeueAllAsync()
    Worker->>Worker: CreateScope() -> Scoped ITypingResultRepository
    Worker->>SQL: 14. SqlBulkCopy.WriteToServerAsync (бинарный протокол TDS BCP)
```

---

## 7. Блоки 1, 3 и Алгоритмический практикум

> **Статьи роадмапа**:
>
> - [Wikipedia: ООП](https://ru.wikipedia.org/wiki/%D0%9E%D0%B1%D1%8A%D0%B5%D0%BA%D1%82%D0%BD%D0%BE-%D0%BE%D1%80%D0%B8%D0%B5%D0%BD%D1%82%D0%B8%D1%80%D0%BE%D0%B2%D0%B0%D0%BD%D0%BD%D0%BE%D0%B5_%D0%BF%D1%80%D0%BE%D0%B3%D1%80%D0%B0%D0%BC%D0%BC%D0%B8%D1%80%D0%BE%D0%B2%D0%B0%D0%BD%D0%B8%D0%B5)
> - [Web-Creator: SOLID](https://web-creator.ru/articles/solid)
> - [Refactoring Guru: Паттерны проектирования](https://refactoring.guru/ru/design-patterns)
> - [Foxminded: Алгоритмы сортировок](https://foxminded.ua/ru/algoritmy-sortirovki/)
> - [Яндекс Практикум: Структуры данных](https://practicum.yandex.ru/blog/10-osnovnyh-struktur-dannyh/)
> - [Habr: DRY, KISS, YAGNI](https://habr.com/ru/companies/itelma/articles/546372/)
> - [Pro Git Book: Ветвление, коммиты, удаленная работа](https://git-scm.com/book/ru/v2/)

### 7.1. Основы разработки: ООП, SOLID, Паттерны, DRY/KISS/YAGNI

* **SOLID**: `PasswordHasher` отвечает только за криптографию (SRP); добавление новых форматов экспорта через интерфейсы (OCP); репозитории взаимозаменяемы с моками (LSP); интерфейс `IEmailSender` сфокусирован (ISP); контроллеры зависят от абстракций (DIP).
* **Паттерны**: Repository (доступ к данным), Factory Method (`IDbConnectionFactory`), Chain of Responsibility (конвейер Middleware), Producer-Consumer (`Channel<T>`), State / FSM (`TypingSessionService`).
* **DRY/KISS/YAGNI**: Исключение дублирования в `ApiResponse<T>`, отказ от тяжелых фреймворков (Vanilla JS SPA), отказ от сторонних очередей (Kafka/RabbitMQ) в пользу встроенных каналов .NET.

---

### 7.2. Управление версиями Git (по Pro Git Book)

* Ветка `master` выделена под серверное веб-приложение ASP.NET Core Minimal APIs.
* Ветка `desktop-ado-net` хранит исходный архив настольного приложения WPF.
* Исключение сгенерированных файлов (`bin/`, `obj/`, `.vs/`) через `.gitignore`.

---

### 7.3. Разбор алгоритмических задач с LeetCode

#### 1. Remove Duplicates from Sorted Array ([LeetCode #26](https://leetcode.com/problems/remove-duplicates-from-sorted-array/description/?envType=problem-list-v2&envId=array))

* **Условие задачи**: Дан целочисленный массив `nums`, отсортированный по неубыванию. Требуется удалить дубликаты **на месте (`in-place`)** так, чтобы каждый уникальный элемент встречался только один раз, с сохранением их исходного относительного порядка. Измените массив `nums` так, чтобы первые `k` его элементов содержали уникальные значения (остальные элементы в «хвосте» массива за пределами `k` и исходная длина `nums` не имеют значения). Верните количество уникальных элементов `k`.
* **Пример**: `nums = [0, 0, 1, 1, 2]` $\rightarrow$ Возврат: `3`, при этом первые 3 элемента в `nums` становятся `[0, 1, 2, ...]`.
* **Паттерн**: Два указателя (Two Pointers). In-place модификация.
* **Сложность**: Время $O(N)$, Дополнительная память $O(1)$.

```csharp
public int RemoveDuplicates(int[] nums)
{
    if (nums.Length == 0) return 0;
    int slow = 0;
    for (int fast = 1; fast < nums.Length; fast++)
    {
        if (nums[fast] != nums[slow])
        {
            slow++;
            nums[slow] = nums[fast];
        }
    }
    return slow + 1;
}
```

#### 2. Linked List Cycle ([LeetCode #141](https://leetcode.com/problems/linked-list-cycle/description/?envType=problem-list-v2&envId=hash-table))

* **Условие задачи**: Дан указатель `head` на голову односвязного списка (`ListNode`). Определите, содержит ли список **цикл** (существует ли узел, в который можно попасть повторно, непрерывно переходя по ссылкам `next`). Верните `true`, если цикл есть, и `false` — если список заканчивается `null`. Дополнительное требование: решить задачу с затратами памяти $O(1)$ (не используя `HashSet` для хранения посещённых узлов).
* **Пример**: Список `3 -> 2 -> 0 -> -4`, где `next` узла `-4` указывает обратно на узел `2` $\rightarrow$ Возврат: `true`.
* **Паттерн**: Алгоритм Флойда «Черепаха и заяц» (быстрый и медленный указатели).
* **Сложность**: Время $O(N)$, Дополнительная память $O(1)$.

```csharp
public bool HasCycle(ListNode head)
{
    if (head == null || head.next == null) return false;
    ListNode slow = head, fast = head;
    while (fast != null && fast.next != null)
    {
        slow = slow.next;
        fast = fast.next.next;
        if (slow == fast) return true;
    }
    return false;
}
```

#### 3. First Unique Character in a String ([LeetCode #387](https://leetcode.com/problems/first-unique-character-in-a-string/description/?envType=problem-list-v2&envId=string))

* **Условие задачи**: Дана строка `s`, состоящая только из строчных латинских букв (`'a'`–`'z'`). Найдите **первый неповторяющийся символ** в этой строке (символ, который встречается в ней ровно 1 раз) и верните его индекс (нумерация с `0`). Если такого символа нет, верните `-1`.
* **Пример**: `s = "loveleetcode"` $\rightarrow$ Возврат: `2` (буква `'v'` по индексу `2` уникальна, тогда как `'l'` и `'o'` повторяются далее).
* **Паттерн**: Частотный массив (Frequency Array) фиксированной длины 26.
* **Сложность**: Время $O(N)$, Память $O(1)$ (константный массив `int[26]`).

```csharp
public int FirstUniqChar(string s)
{
    int[] count = new int[26];
    for (int i = 0; i < s.Length; i++) count[s[i] - 'a']++;
    for (int i = 0; i < s.Length; i++)
        if (count[s[i] - 'a'] == 1) return i;
    return -1;
}
```

#### 4. Climbing Stairs ([LeetCode #70](https://leetcode.com/problems/climbing-stairs/description/?envType=problem-list-v2&envId=dynamic-programming))

* **Условие задачи**: Вы поднимаетесь по лестнице, состоящей из `n` ступенек. За один ход можно шагнуть либо на **1 ступеньку**, либо сразу на **2 ступеньки**. Посчитайте и верните, сколькими различными способами можно добраться до самой вершины (ступеньки номер `n`).
* **Пример**: `n = 3` $\rightarrow$ Возврат: `3` (три комбинации шагов: `1+1+1`, `1+2`, `2+1`).
* **Паттерн**: Динамическое программирование (числа Фибоначчи $dp[n] = dp[n-1] + dp[n-2]$).
* **Сложность**: Время $O(N)$, Память $O(1)$ (хранение двух переменных).

```csharp
public int ClimbStairs(int n)
{
    if (n <= 2) return n;
    int prev2 = 1, prev1 = 2;
    for (int i = 3; i <= n; i++)
    {
        int current = prev1 + prev2;
        prev2 = prev1;
        prev1 = current;
    }
    return prev1;
}
```

#### 5. Maximal Rectangle ([LeetCode #85](https://leetcode.com/problems/maximal-rectangle/description/))

* **Условие задачи**: Дана двумерная бинарная матрица `matrix` размером `rows x cols`, заполненная символами `'0'` и `'1'`. Найдите самый большой по площади **прямоугольник**, состоящий исключительно из символов `'1'`, и верните его **площадь**.
* **Пример**: В матрице, содержащей сплошной прямоугольный блок из `'1'` размером $2 \times 3$, ответ будет `6`.
* **Паттерн**: Гистограмма + монотонный стек (Monotonic Stack).
* **Сложность**: Время $O(N \times M)$, Память $O(M)$.

```csharp
public int MaximalRectangle(char[][] matrix)
{
    if (matrix.Length == 0) return 0;
    int rows = matrix.Length, cols = matrix[0].Length;
    int[] heights = new int[cols];
    int maxArea = 0;

    for (int r = 0; r < rows; r++)
    {
        for (int c = 0; c < cols; c++)
            heights[c] = matrix[r][c] == '1' ? heights[c] + 1 : 0;
        maxArea = Math.Max(maxArea, LargestRectangleArea(heights));
    }
    return maxArea;
}

private int LargestRectangleArea(int[] heights)
{
    Stack<int> stack = new();
    int max = 0, n = heights.Length;
    for (int i = 0; i <= n; i++)
    {
        int h = (i == n) ? 0 : heights[i];
        while (stack.Count > 0 && h < heights[stack.Peek()])
        {
            int height = heights[stack.Pop()];
            int width = stack.Count == 0 ? i : i - stack.Peek() - 1;
            max = Math.Max(max, height * width);
        }
        stack.Push(i);
    }
    return max;
}
```

---

### 7.4. Алгоритмические решения в проекте ([AlgorithmService.cs](file:///d:/Учёба/СУБД/курсач/src/TypingTrainer.WebApi/Services/AlgorithmService.cs))

1. **Расстояние Левенштейна (Dynamic Programming)**: Матрица $DP[N+1, M+1]$ с обратным проходом (Backtracking) для подсчета замен, вставок и удалений.
2. **Префиксное дерево (Trie)**: Потокобезопасная коллекция на базе `ConcurrentDictionary` для быстрого поиска слов по префиксу.
3. **Быстрая сортировка (`QuickSort<T>`)**: Обобщенный алгоритм Хоара с произвольным компаратором `IComparer<T>`.
4. **Скользящее окно (Sliding Window)**: Анализ динамической скорости и точности в интервалах по 5 секунд.

---

## 8. Шпаргалка для собеседования и защиты курсового проекта

1. **В: Почему I/O операции в C# не блокируют потоки и не требуют создания нового потока?**
   * *О*: Благодаря портам завершения ввода-вывода ядра ОС (**IOCP**). При вызове `await connection.OpenAsync()` дескриптор сокета регистрируется в IOCP, а поток выполнения C# немедленно возвращается в `ThreadPool`. Когда ответ приходит, аппаратное прерывание сигнализирует IOCP, и любой свободный поток возобновляет работу метода с сохраненной точки машины `IAsyncStateMachine`.
2. **В: В чем разница между `Task` и `ValueTask`?**
   * *О*: `Task` — ссылочный класс (аллокация в куче). `ValueTask` — структура (значимый тип). При синхронном завершении операции `ValueTask` не производит аллокаций памяти в куче, что критично для высоконагруженных очередей вроде `TelemetryChannelQueue.EnqueueAsync`.
3. **В: Что такое «Captive Dependency» и как она решена в проекте?**
   * *О*: Ошибка, когда `Scoped`-служба внедряется в `Singleton`, оставаясь в памяти навечно. В проекте `TelemetryBackgroundWorker` внедряет фабрику `IServiceScopeFactory` и при каждом получении пакета создает временную область `using var scope = _scopeFactory.CreateScope()`, безопасно разрешая `Scoped` репозиторий.
4. **В: Как свойство Durability (Долговечность) гарантируется в MS SQL Server?**
   * *О*: Механизмом **Write-Ahead Logging (WAL)**: любые изменения сначала физически сбрасываются на диск в файл журнала транзакций `TypingTrainerDb_log.ldf`, и лишь затем подтверждается команда `COMMIT`. При аварии питания фаза Recovery восстанавливает состояние базы по логу.
5. **В: Зачем в хранимой процедуре нужна директива `SET XACT_ABORT ON`?**
   * *О*: По умолчанию в SQL Server при возникновении run-time ошибок транзакция может не откатиться автоматически, продолжая выполнять следующие команды. Директива `SET XACT_ABORT ON` принуждает SQL Server немедленно прервать выполнение и полностью откатить (`ROLLBACK`) всю транзакцию при первом же сбое.
6. **В: Чем `SqlBulkCopy` превосходит множественные команды `INSERT`?**
   * *О*: Обычный `INSERT` выполняет сетевой round-trip на каждую строку или парсит огромный текст. `SqlBulkCopy` передает сырые структурированные данные по бинарному протоколу **BCP** потока TDS с минимальным логированием, работая в 50–100 раз быстрее.
7. **В: Как симметричное и асимметричное шифрование объединяются в HTTPS?**
   * *О*: Асимметричное шифрование (RSA, ECDH) и сертификаты X.509 применяются только на этапе рукопожатия TLS 1.3 для аутентификации сервера и выработки общего сессионного ключа. Весь последующий полезный HTTP-трафик шифруется сверхбыстрым симметричным шифром AES-256-GCM этим ключом.
8. **В: Почему для паролей выбран PBKDF2 со 100 000 итерациями и солью, а не SHA-256?**
   * *О*: Обычный SHA-256 вычисляется слишком быстро, что позволяет перебирать миллиарды хэшей в секунду на GPU с помощью радужных таблиц. PBKDF2 использует 128-битную случайную соль (уничтожает радужные таблицы) и 100 000 итераций HMAC-SHA512 (замедляет брутфорс). Проверка выполняется через `CryptographicOperations.FixedTimeEquals` против тайминг-атак.
9. **В: Чем уровень изоляции `Read Committed` отличается от `Serializable`?**
   * *О*: `Read Committed` устраняет грязное чтение, отпуская Shared-блокировки сразу после чтения строки, но допускает неповторяющееся и фантомное чтение. `Serializable` предотвращает абсолютно все аномалии за счет блокировки диапазонов ключей (Key-Range Locks), но существенно снижает параллелизм.
10. **В: Что такое Connection Pooling в ADO.NET?**
    * *О*: Драйвер `Microsoft.Data.SqlClient` поддерживает пул прогретых физических TCP-сокетов с базой. Вызов `OpenAsync()` не инициирует новое сетевое рукопожатие, а извлекает готовое соединение из пула за 0.1 мс. Вызов `CloseAsync()` очищает состояние (`sp_reset_connection`) и возвращает сокет в пул.

---

*Документ подготовлен с прямым учетом 34 первоисточников плана развития .NET (Modsen Roadmap) и архитектуры проекта TypingTrainer.*
