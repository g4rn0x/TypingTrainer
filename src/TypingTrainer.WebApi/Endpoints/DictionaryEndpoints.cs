using Microsoft.AspNetCore.Mvc;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Common;
using TypingTrainer.WebApi.Services;

namespace TypingTrainer.WebApi.Endpoints;

public record SetDictionaryStatusRequest(bool IsActive);

public static class DictionaryEndpoints
{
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

            var words = list.SelectMany(d => d.TextContent.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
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
            if (string.IsNullOrWhiteSpace(dictionary.Title) || string.IsNullOrWhiteSpace(dictionary.TextContent))
            {
                return Results.BadRequest(ApiResponse<object>.Fail("Название и содержимое словаря не могут быть пустыми."));
            }

            var newId = await dictRepo.AddDictionaryAsync(dictionary, ct);
            dictionary.DictionaryId = newId;

            return Results.Created($"/api/dictionaries/{newId}", ApiResponse<Dictionary>.Ok(dictionary, "Словарь успешно добавлен."));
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
            var tempPath = Path.Combine(Path.GetTempPath(), $"dictionaries_{Guid.NewGuid():N}.json");
            try
            {
                await exportService.ExportDictionariesToJsonAsync(list, tempPath, ct);
                var bytes = await File.ReadAllBytesAsync(tempPath, ct);
                return Results.File(bytes, "application/json", "dictionaries.json");
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }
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
                var tempPath = Path.Combine(Path.GetTempPath(), $"import_{Guid.NewGuid():N}.json");
                try
                {
                    await using (var fs = File.Create(tempPath))
                    {
                        await file.CopyToAsync(fs, ct);
                    }
                    dictionaries = await importService.ImportDictionariesFromJsonAsync(tempPath, ct);
                }
                finally
                {
                    if (File.Exists(tempPath))
                    {
                        try { File.Delete(tempPath); } catch { }
                    }
                }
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
                if (string.IsNullOrWhiteSpace(dict.Title) || string.IsNullOrWhiteSpace(dict.TextContent))
                    continue;

                dict.SymbolCount = dict.TextContent.Length;
                await dictRepo.AddDictionaryAsync(dict, ct);
                importedCount++;
            }

            return Results.Ok(ApiResponse<object>.Ok(new { importedCount }, $"Успешно импортировано словарей: {importedCount}."));
        });

        return app;
    }
}
