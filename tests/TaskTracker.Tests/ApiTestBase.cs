using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// Shared helpers for the integration tests of the versioned API.
public abstract class ApiTestBase : IDisposable
{
    protected const string Tasks = "/api/v1/tasks";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected TaskTrackerFactory Factory { get; } = new();
    protected HttpClient Client { get; }

    protected ApiTestBase() => Client = Factory.CreateClient();

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task<TaskItem> CreateAsync(object body)
    {
        var response = await Client.PostAsJsonAsync(Tasks, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync<TaskItem>(response);
    }

    protected Task<TaskItem> CreateAsync(string title) => CreateAsync(new { title });

    protected async Task<string[]> TitlesAsync(string query) =>
        (await Client.GetFromJsonAsync<List<TaskItem>>(Tasks + query, Json))!.Select(t => t.Title).ToArray();

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    protected static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadJsonAsync(response);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _),
            $"Expected a validation error for '{field}'.");
    }
}
