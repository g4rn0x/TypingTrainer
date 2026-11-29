using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TypingTrainer.BLL.Services;
using TypingTrainer.DAL.Repositories;
using TypingTrainer.Domain.Entities;
using TypingTrainer.WebApi.Endpoints;

namespace TypingTrainer.Tests;

[TestClass]
public class DictionaryEndpointsTests
{
    private sealed class InMemoryDictionaryRepository : IDictionaryRepository
    {
        private readonly List<Dictionary> _items = new();
        private int _nextId = 1;

        public Task<List<Dictionary>> GetActiveDictionariesAsync(string? languageCode = null, string? difficulty = null, string? category = null, CancellationToken cancellationToken = default)
        {
            var query = _items.Where(d => d.IsActive);
            if (!string.IsNullOrEmpty(languageCode)) query = query.Where(d => d.LanguageCode == languageCode);
            if (!string.IsNullOrEmpty(difficulty)) query = query.Where(d => d.DifficultyLevel == difficulty);
            if (!string.IsNullOrEmpty(category)) query = query.Where(d => d.Category == category);
            return Task.FromResult(query.Select(Clone).ToList());
        }

        public Task<Dictionary?> GetByIdAsync(int dictionaryId, CancellationToken cancellationToken = default)
        {
            var found = _items.FirstOrDefault(d => d.DictionaryId == dictionaryId);
            return Task.FromResult(found == null ? null : Clone(found));
        }

        public Task<int> AddDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default)
        {
            var id = _nextId++;
            var copy = Clone(dictionary);
            copy.DictionaryId = id;
            copy.SymbolCount = copy.TextContent.Length;
            copy.CreatedAt = DateTime.UtcNow;
            _items.Add(copy);
            dictionary.DictionaryId = id;
            return Task.FromResult(id);
        }

        public Task<bool> UpdateDictionaryAsync(Dictionary dictionary, CancellationToken cancellationToken = default)
        {
            var existing = _items.FirstOrDefault(d => d.DictionaryId == dictionary.DictionaryId);
            if (existing == null) return Task.FromResult(false);

            existing.Title = dictionary.Title;
            existing.TextContent = dictionary.TextContent;
            existing.LanguageCode = dictionary.LanguageCode;
            existing.DifficultyLevel = dictionary.DifficultyLevel;
            existing.Category = dictionary.Category;
            existing.SymbolCount = dictionary.TextContent.Length;
            existing.IsActive = dictionary.IsActive;
            dictionary.SymbolCount = existing.SymbolCount;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteDictionaryAsync(int dictionaryId, CancellationToken cancellationToken = default)
        {
            var removed = _items.RemoveAll(d => d.DictionaryId == dictionaryId);
            return Task.FromResult(removed > 0);
        }

        public Task<List<Dictionary>> GetAllDictionariesAdminAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_items.Select(Clone).ToList());
        }

        public Task SetActiveStatusAsync(int dictionaryId, bool isActive, CancellationToken cancellationToken = default)
        {
            var existing = _items.FirstOrDefault(d => d.DictionaryId == dictionaryId);
            if (existing != null) existing.IsActive = isActive;
            return Task.CompletedTask;
        }

        private static Dictionary Clone(Dictionary d) => new()
        {
            DictionaryId = d.DictionaryId,
            Title = d.Title,
            TextContent = d.TextContent,
            LanguageCode = d.LanguageCode,
            DifficultyLevel = d.DifficultyLevel,
            Category = d.Category,
            SymbolCount = d.SymbolCount,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt
        };
    }

    private static async Task<(WebApplication App, HttpClient Client)> StartTestHostAsync(InMemoryDictionaryRepository repo)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<IDictionaryRepository>(repo);
        builder.Services.AddSingleton<IAlgorithmService, AlgorithmService>();
        builder.Services.AddSingleton<IExportImportService, JsonExportImportService>();

        var app = builder.Build();
        app.MapDictionaryEndpoints();
        await app.StartAsync();

        var address = app.Urls.First();
        var client = new HttpClient { BaseAddress = new Uri(address) };
        return (app, client);
    }

    [TestMethod]
    public async Task CrudLifecycle_CreateViewEditLanguageAndDifficultyThenDelete_WorksEndToEnd()
    {
        var repo = new InMemoryDictionaryRepository();
        var (app, client) = await StartTestHostAsync(repo);
        try
        {
            // 1. Create a Words dictionary
            var createResp = await client.PostAsJsonAsync("/api/dictionaries", new
            {
                title = "Initial Words",
                textContent = "alpha beta gamma delta",
                languageCode = "en-US",
                difficultyLevel = "Beginner",
                category = "Words",
                isActive = true
            });
            Assert.AreEqual(HttpStatusCode.Created, createResp.StatusCode);

            // 2. View via admin list & GET by id
            var adminList = await client.GetFromJsonAsync<List<Dictionary>>("/api/dictionaries/admin");
            Assert.IsNotNull(adminList);
            Assert.AreEqual(1, adminList.Count);
            var id = adminList[0].DictionaryId;
            Assert.AreEqual("alpha beta gamma delta", adminList[0].TextContent);

            var getByIdJson = await client.GetFromJsonAsync<JsonElement>($"/api/dictionaries/{id}");
            Assert.AreEqual("alpha beta gamma delta", getByIdJson.GetProperty("data").GetProperty("textContent").GetString());

            // 3. Edit: remove 'alpha', add 'omega zeta', intentionally change language to ru-RU and difficulty to Advanced
            var updateResp = await client.PutAsJsonAsync($"/api/dictionaries/{id}", new
            {
                title = "Edited Words Pool",
                textContent = "beta gamma delta omega zeta",
                languageCode = "ru-RU",
                difficultyLevel = "Advanced",
                category = "Words"
            });
            Assert.AreEqual(HttpStatusCode.OK, updateResp.StatusCode);

            var updatedJson = await client.GetFromJsonAsync<JsonElement>($"/api/dictionaries/{id}");
            var updatedData = updatedJson.GetProperty("data");
            Assert.AreEqual("Edited Words Pool", updatedData.GetProperty("title").GetString());
            Assert.AreEqual("beta gamma delta omega zeta", updatedData.GetProperty("textContent").GetString());
            Assert.AreEqual("ru-RU", updatedData.GetProperty("languageCode").GetString());
            Assert.AreEqual("Advanced", updatedData.GetProperty("difficultyLevel").GetString());
            Assert.AreEqual("beta gamma delta omega zeta".Length, updatedData.GetProperty("symbolCount").GetInt32());

            // 4. Verify active query returns it under new language/difficulty and NOT old
            var oldPool = await client.GetFromJsonAsync<List<Dictionary>>("/api/dictionaries?language=en-US&difficulty=Beginner&category=Words");
            Assert.AreEqual(0, oldPool!.Count);

            var newPool = await client.GetFromJsonAsync<List<Dictionary>>("/api/dictionaries?language=ru-RU&difficulty=Advanced&category=Words");
            Assert.AreEqual(1, newPool!.Count);
            Assert.AreEqual("Edited Words Pool", newPool[0].Title);

            // 5. Delete dictionary
            var delResp = await client.DeleteAsync($"/api/dictionaries/{id}");
            Assert.AreEqual(HttpStatusCode.OK, delResp.StatusCode);

            var afterDelList = await client.GetFromJsonAsync<List<Dictionary>>("/api/dictionaries/admin");
            Assert.AreEqual(0, afterDelList!.Count);

            // 6. Deleting missing ID returns 404
            var delMissingResp = await client.DeleteAsync($"/api/dictionaries/{id}");
            Assert.AreEqual(HttpStatusCode.NotFound, delMissingResp.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    [TestMethod]
    public async Task UpdateDictionary_InvalidPayloadOrMissingId_ReturnsExpectedErrorStatus()
    {
        var repo = new InMemoryDictionaryRepository();
        var id = await repo.AddDictionaryAsync(new Dictionary
        {
            Title = "Existing",
            TextContent = "some content",
            LanguageCode = "ru-RU",
            DifficultyLevel = "Beginner",
            Category = "Text"
        });

        var (app, client) = await StartTestHostAsync(repo);
        try
        {
            var notFoundResp = await client.PutAsJsonAsync("/api/dictionaries/9999", new
            {
                title = "X",
                textContent = "Y",
                languageCode = "ru-RU",
                difficultyLevel = "Beginner",
                category = "Text"
            });
            Assert.AreEqual(HttpStatusCode.NotFound, notFoundResp.StatusCode);

            var badReqResp = await client.PutAsJsonAsync($"/api/dictionaries/{id}", new
            {
                title = "",
                textContent = "valid text",
                languageCode = "ru-RU",
                difficultyLevel = "Beginner",
                category = "Text"
            });
            Assert.AreEqual(HttpStatusCode.BadRequest, badReqResp.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
