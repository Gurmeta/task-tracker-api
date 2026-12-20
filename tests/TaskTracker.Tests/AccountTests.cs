using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// Registration, sign-in and the separation of private and public tasks.
public class AccountTests : ApiTestBase
{
    private const string Auth = "/api/v1/auth";
    private const string Password = "a-long-test-password";

    private async Task<HttpClient> SignedInAsync(string name)
    {
        var response = await Client.PostAsJsonAsync(
            $"{Auth}/register", new { email = $"{name}@example.com", displayName = name, password = Password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var session = await ReadAsync<AuthResponse>(response);

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return client;
    }

    private static async Task<TaskItem> CreateAsAsync(HttpClient client, string title) =>
        await ReadAsync<TaskItem>(await client.PostAsJsonAsync(Tasks, new { title }));

    private static async Task<string[]> TitlesAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<List<TaskItem>>(Tasks + query, Json))!.Select(t => t.Title).ToArray();

    [Fact]
    public async Task Register_ThenLoginAndMe_ReturnTheSameUser()
    {
        using var ada = await SignedInAsync("Ada");

        var login = await Client.PostAsJsonAsync($"{Auth}/login", new { email = " ADA@Example.com ", password = Password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var me = await ada.GetFromJsonAsync<UserResponse>($"{Auth}/me", Json);
        Assert.Equal((await ReadAsync<AuthResponse>(login)).User.Id, me!.Id);
        Assert.Equal("ada@example.com", me.Email);
        Assert.Equal(HttpStatusCode.NoContent, (await ada.PostAsync($"{Auth}/logout", null)).StatusCode);
    }

    [Fact]
    public async Task Responses_NeverContainThePasswordOrItsHash()
    {
        var response = await Client.PostAsJsonAsync(
            $"{Auth}/register", new { email = "a@example.com", displayName = "A", password = Password });

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(Password, body);
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_WithATakenEmail_IsAConflict()
    {
        using var ada = await SignedInAsync("ada");

        var response = await Client.PostAsJsonAsync(
            $"{Auth}/register", new { email = "ADA@example.com", displayName = "Other", password = Password });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", "Name", Password, "email")]
    [InlineData("a@example.com", "", Password, "displayName")]
    [InlineData("a@example.com", "Name", "too-short", "password")]
    public async Task Register_ValidatesTheFields(string email, string displayName, string password, string field)
    {
        var response = await Client.PostAsJsonAsync($"{Auth}/register", new { email, displayName, password });

        await AssertValidationErrorAsync(response, field);
    }

    [Theory]
    [InlineData("ada@example.com", "a-wrong-password")]
    [InlineData("nobody@example.com", Password)]
    public async Task Login_WithWrongCredentials_IsRefused(string email, string password)
    {
        using var ada = await SignedInAsync("ada");

        var response = await Client.PostAsJsonAsync($"{Auth}/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidToken_IsRefusedInsteadOfTreatedAsAnonymous()
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");

        var response = await Client.PostAsJsonAsync(Tasks, new { title = "meant to be private" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Client.DefaultRequestHeaders.Authorization = null;
        Assert.Empty(await TitlesAsync(""));
    }

    [Fact]
    public async Task TokenSignedWithAnotherKey_IsRefused()
    {
        // Every factory without a configured key makes its own.
        using var other = new TaskTrackerFactory();
        var session = await ReadAsync<AuthResponse>(await other.CreateClient().PostAsJsonAsync(
            $"{Auth}/register", new { email = "a@example.com", displayName = "A", password = Password }));
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(Tasks)).StatusCode);
    }

    [Theory]
    [InlineData("GET", $"{Auth}/me")]
    [InlineData("POST", $"{Auth}/logout")]
    public async Task AccountEndpoints_NeedAToken(string method, string url)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PrivateTasks_AreOnlyVisibleToTheirOwner()
    {
        using var ada = await SignedInAsync("ada");
        using var bob = await SignedInAsync("bob");
        await CreateAsync("public");
        var secret = await CreateAsAsync(ada, "ada's secret");
        var url = $"{Tasks}/{secret.Id}";

        Assert.Equal(["public", "ada's secret"], await TitlesAsync(ada));
        Assert.Equal(["public"], await TitlesAsync(bob));
        Assert.Empty(await TitlesAsync(Client, "?search=secret&includeDeleted=true"));

        foreach (var client in new[] { bob, Client })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PatchAsJsonAsync(url, new { title = "x" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{url}?permanent=true")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"{url}/restore", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{url}/history")).StatusCode);
            Assert.DoesNotContain("secret", await client.GetStringAsync("/api/v1/events"));
            Assert.Equal(1, (await client.GetFromJsonAsync<TaskStats>($"{Tasks}/stats", Json))!.Total);
        }

        var bulk = await ReadAsync<BulkUpdateResponse>(
            await bob.PatchAsJsonAsync($"{Tasks}/bulk", new { ids = new[] { secret.Id }, status = "Done" }));
        Assert.Equal([secret.Id], bulk.NotFoundIds);
        Assert.Equal(TaskItemStatus.Todo, (await ada.GetFromJsonAsync<TaskItem>(url, Json))!.Status);
    }

    [Fact]
    public async Task History_RecordsWhoMadeTheChange()
    {
        using var ada = await SignedInAsync("Ada");
        var shared = await CreateAsync("shared");

        await ada.PatchAsJsonAsync($"{Tasks}/{shared.Id}", new { status = "Done" });

        var history = await Client.GetFromJsonAsync<List<TaskEvent>>($"{Tasks}/{shared.Id}/history", Json);
        Assert.Equal(["Ada", null], history!.Select(e => e.ActorName));
    }

    [Fact]
    public async Task IdempotencyKeys_BelongToOneUser()
    {
        using var ada = await SignedInAsync("ada");
        using var bob = await SignedInAsync("bob");
        foreach (var client in new[] { ada, bob, Client })
        {
            client.DefaultRequestHeaders.Add("Idempotency-Key", "same-key");
        }

        var first = await CreateAsAsync(ada, "report");
        var replay = await CreateAsAsync(ada, "report");
        var second = await CreateAsAsync(bob, "report");
        var anonymous = await CreateAsAsync(Client, "report");

        Assert.Equal(first.Id, replay.Id);
        Assert.Equal(3, new[] { first.Id, second.Id, anonymous.Id }.Distinct().Count());
    }

    [Fact]
    public async Task SignIn_HasItsOwnLowerRateLimit()
    {
        using WebApplicationFactory<Program> limited =
            Factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPermitLimit", "2"));
        var client = limited.CreateClient();
        var body = new { email = "nobody@example.com", password = Password };

        await client.PostAsJsonAsync($"{Auth}/login", body);
        await client.PostAsJsonAsync($"{Auth}/login", body);
        var third = await client.PostAsJsonAsync($"{Auth}/login", body);

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Tasks)).StatusCode);
    }

    [Fact]
    public void ShortSigningKey_StopsTheStart()
    {
        using var weak = Factory.WithWebHostBuilder(b => b.UseSetting("Auth:SigningKey", "too-short"));

        Assert.Throws<InvalidOperationException>(() => weak.CreateClient());
    }
}
