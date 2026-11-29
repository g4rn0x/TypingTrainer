using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public record SetDictionaryStatusRequest(bool IsActive);

public record UpdateDictionaryRequest(
    string Title,
    string TextContent,
    string LanguageCode,
    string DifficultyLevel,
    string Category,
    bool? IsActive = null);

public static class DictionaryEndpoints
{
    private static readonly HashSet<string> AllowedLanguages = new(StringComparer.Ordinal) { "ru-RU", "en-US" };
    private static readonly HashSet<string> AllowedDifficulties = new(StringComparer.Ordinal) { "Beginner", "Intermediate", "Advanced" };
    private static readonly HashSet<string> AllowedCategories = new(StringComparer.Ordinal) { "Words", "Text" };

    public static (bool IsValid, string? ErrorMessage) ValidateDictionaryFields(
        string? title,
        string? textContent,
        string? languageCode,
        string? difficultyLevel,
        string? category)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(textContent))
        {
            return (false, "Название и содержимое словаря не могут быть пустыми.");
        }

        if (title.Trim().Length > 100)
        {
            return (false, "Название словаря не должно превышать 100 символов.");
        }

        if (string.IsNullOrWhiteSpace(languageCode) || !AllowedLanguages.Contains(languageCode.Trim()))
        {
            return (false, "Некорректный код языка словаря. Допустимые значения: ru-RU, en-US.");
        }

        if (string.IsNullOrWhiteSpace(difficultyLevel) || !AllowedDifficulties.Contains(difficultyLevel.Trim()))
        {
            return (false, "Некорректный уровень сложности словаря. Допустимые значения: Beginner, Intermediate, Advanced.");
        }

        if (string.IsNullOrWhiteSpace(category) || !AllowedCategories.Contains(category.Trim()))
        {
            return (false, "Некорректная категория словаря. Допустимые значения: Words, Text.");
        }

        return (true, null);
    }

    public static IEndpointRouteBuilder MapDictionaryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dictionaries").WithTags("Dictionaries");

        group.MapGet("/", async (
            [FromQuery] string? language,
            [FromQuery] string? difficulty,
            [FromQuery] string? category,
            IDictionaryRepository dictRepo,
            IAlgorithmService algorithmService,
            CancellationToken ct) =>
        {
            var list = await dictRepo.GetActiveDictionariesAsync(language, difficulty, category, ct);

            var words = list.SelectMany(d => d.TextContent.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            algorithmService.PopulateTrie(words);

            return Results.Ok(list);
        });

        group.MapGet("/admin", async (
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var list = await dictRepo.GetAllDictionariesAdminAsync(ct);
            return Results.Ok(list);
        });

        group.MapGet("/{id:int}", async (
            int id,
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var dict = await dictRepo.GetByIdAsync(id, ct);
            if (dict == null)
            {
                return Results.NotFound(ApiResponse<object>.Fail($"Словарь с ID {id} не найден."));
            }
            return Results.Ok(ApiResponse<Dictionary>.Ok(dict));
        });

        group.MapPost("/", async (
            [FromBody] Dictionary dictionary,
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var category = string.IsNullOrWhiteSpace(dictionary.Category) ? "Words" : dictionary.Category.Trim();
            var language = string.IsNullOrWhiteSpace(dictionary.LanguageCode) ? "ru-RU" : dictionary.LanguageCode.Trim();
            var difficulty = string.IsNullOrWhiteSpace(dictionary.DifficultyLevel) ? "Beginner" : dictionary.DifficultyLevel.Trim();

            var (isValid, errorMessage) = ValidateDictionaryFields(dictionary.Title, dictionary.TextContent, language, difficulty, category);
            if (!isValid)
            {
                return Results.BadRequest(ApiResponse<object>.Fail(errorMessage!));
            }

            dictionary.Title = dictionary.Title.Trim();
            dictionary.TextContent = dictionary.TextContent.Trim();
            dictionary.LanguageCode = language;
            dictionary.DifficultyLevel = difficulty;
            dictionary.Category = category;
            dictionary.SymbolCount = dictionary.TextContent.Length;

            var newId = await dictRepo.AddDictionaryAsync(dictionary, ct);
            dictionary.DictionaryId = newId;

            return Results.Created($"/api/dictionaries/{newId}", ApiResponse<Dictionary>.Ok(dictionary, "Словарь успешно добавлен."));
        });

        group.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpdateDictionaryRequest request,
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var existing = await dictRepo.GetByIdAsync(id, ct);
            if (existing == null)
            {
                return Results.NotFound(ApiResponse<object>.Fail($"Словарь с ID {id} не найден."));
            }

            var (isValid, errorMessage) = ValidateDictionaryFields(
                request.Title,
                request.TextContent,
                request.LanguageCode,
                request.DifficultyLevel,
                request.Category);

            if (!isValid)
            {
                return Results.BadRequest(ApiResponse<object>.Fail(errorMessage!));
            }

            existing.Title = request.Title.Trim();
            existing.TextContent = request.TextContent.Trim();
            existing.LanguageCode = request.LanguageCode.Trim();
            existing.DifficultyLevel = request.DifficultyLevel.Trim();
            existing.Category = request.Category.Trim();
            existing.SymbolCount = existing.TextContent.Length;
            if (request.IsActive.HasValue)
            {
                existing.IsActive = request.IsActive.Value;
            }

            var updated = await dictRepo.UpdateDictionaryAsync(existing, ct);
            if (!updated)
            {
                return Results.NotFound(ApiResponse<object>.Fail($"Словарь с ID {id} не найден."));
            }

            return Results.Ok(ApiResponse<Dictionary>.Ok(existing, "Словарь успешно обновлен."));
        });

        group.MapDelete("/{id:int}", async (
            int id,
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var existing = await dictRepo.GetByIdAsync(id, ct);
            if (existing == null)
            {
                return Results.NotFound(ApiResponse<object>.Fail($"Словарь с ID {id} не найден."));
            }

            await dictRepo.DeleteDictionaryAsync(id, ct);
            return Results.Ok(ApiResponse<object>.Ok(new { id }, "Словарь успешно удален."));
        });

        group.MapPut("/{id:int}/status", async (
            int id,
            [FromBody] SetDictionaryStatusRequest request,
            IDictionaryRepository dictRepo,
            CancellationToken ct) =>
        {
            var dict = await dictRepo.GetByIdAsync(id, ct);
            if (dict == null)
            {
                return Results.NotFound(ApiResponse<object>.Fail($"Словарь с ID {id} не найден."));
            }

            await dictRepo.SetActiveStatusAsync(id, request.IsActive, ct);
            return Results.Ok(ApiResponse<object>.Ok(new { id, isActive = request.IsActive }, "Статус словаря обновлен."));
        });

        group.MapGet("/search-prefix", (
            [FromQuery] string prefix,
            [FromQuery] int? limit,
            IAlgorithmService algorithmService) =>
        {
            var results = algorithmService.SearchWordsByPrefix(prefix, limit ?? 10);
            return Results.Ok(ApiResponse<IReadOnlyList<string>>.Ok(results));
        });

        group.MapGet("/export/json", async (
            IDictionaryRepository dictRepo,
            IExportImportService exportService,
            CancellationToken ct) =>
        {
            var list = await dictRepo.GetAllDictionariesAdminAsync(ct);
            using var ms = new MemoryStream();
            await exportService.ExportDictionariesToJsonStreamAsync(list, ms, ct);
            return Results.File(ms.ToArray(), "application/json", "dictionaries.json");
        });

        group.MapPost("/import/json", async (
            HttpRequest request,
            IDictionaryRepository dictRepo,
            IExportImportService importService,
            CancellationToken ct) =>
        {
            List<Dictionary>? dictionaries = null;

            if (request.HasFormContentType && request.Form.Files.Count > 0)
            {
                var file = request.Form.Files[0];
                await using var stream = file.OpenReadStream();
                dictionaries = await importService.ImportDictionariesFromJsonStreamAsync(stream, ct);
            }
            else
            {
                dictionaries = await request.ReadFromJsonAsync<List<Dictionary>>(ct);
            }

            if (dictionaries == null || dictionaries.Count == 0)
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Файл не содержит валидных словарей для импорта."));
            }

            int importedCount = 0;
            foreach (var dict in dictionaries)
            {
                var category = string.IsNullOrWhiteSpace(dict.Category) ? "Words" : dict.Category.Trim();
                var language = string.IsNullOrWhiteSpace(dict.LanguageCode) ? "ru-RU" : dict.LanguageCode.Trim();
                var difficulty = string.IsNullOrWhiteSpace(dict.DifficultyLevel) ? "Beginner" : dict.DifficultyLevel.Trim();

                var (isValid, _) = ValidateDictionaryFields(dict.Title, dict.TextContent, language, difficulty, category);
                if (!isValid)
                    continue;

                dict.Title = dict.Title.Trim();
                dict.TextContent = dict.TextContent.Trim();
                dict.LanguageCode = language;
                dict.DifficultyLevel = difficulty;
                dict.Category = category;
                dict.SymbolCount = dict.TextContent.Length;
                await dictRepo.AddDictionaryAsync(dict, ct);
                importedCount++;
            }

            return Results.Ok(ApiResponse<object>.Ok(new { importedCount }, $"Успешно импортировано словарей: {importedCount}."));
        });

        return app;
    }
}
