using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Models;
using TaskTracker.Api.Webhooks;

namespace TaskTracker.Tests;

// Webhooks, with the network replaced by a receiver that records what it gets.
public sealed class WebhookTests : ApiTestBase
{
    private const string Hooks = "/api/v1/webhooks";
    private const string Secret = "a-test-signing-secret";

    private readonly Receiver _receiver = new();
    private readonly WebApplicationFactory<Program> _app;

    public WebhookTests() =>
        _app = Factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
            services.AddHttpClient(WebhookSender.ClientName).ConfigurePrimaryHttpMessageHandler(() => _receiver)));

    private sealed record Call(string Url, string Event, string Signature, byte[] Body);

    private sealed class Receiver : HttpMessageHandler
    {
        public ConcurrentQueue<Call> Calls { get; } = new();
        public HttpStatusCode Answer { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls.Enqueue(new Call(
                request.RequestUri!.ToString(),
                request.Headers.GetValues("X-TaskTracker-Event").Single(),
                request.Headers.GetValues(WebhookSender.SignatureHeader).Single(),
                await request.Content!.ReadAsByteArrayAsync(ct)));
            return new HttpResponseMessage(Answer);
        }

        // Deliveries happen in the background.
        public async Task<Call[]> WaitForAsync(int count)
        {
            for (var i = 0; i < 200 && Calls.Count < count; i++)
            {
                await Task.Delay(25);
            }

            return Calls.ToArray();
        }
    }

    private async Task<HttpClient> SignedInAsync(string name)
    {
        var client = _app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email = $"{name}@example.com", displayName = name, password = "a-long-test-password" });
        var session = await ReadAsync<AuthResponse>(response);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return client;
    }

    private static Task<HttpResponseMessage> AddHookAsync(HttpClient client, string name, params string[] events) =>
        client.PostAsJsonAsync(Hooks, new
        {
            name,
            url = $"https://{name}.example.com/hook",
            events = events.Length > 0 ? events : [.. WebhookEvents.All],
            secret = Secret
        });

    [Fact]
    public async Task Delivery_IsSignedAndCarriesTheTask()
    {
        using var ada = await SignedInAsync("ada");
        await AddHookAsync(ada, "ada");

        await ada.PostAsJsonAsync(Tasks, new { title = "ship it" });

        var call = Assert.Single(await _receiver.WaitForAsync(1));
        Assert.Equal(WebhookEvents.Created, call.Event);
        Assert.Equal(WebhookSender.Sign(call.Body, Secret), call.Signature);
        Assert.Contains("\"title\":\"ship it\"", Encoding.UTF8.GetString(call.Body));
    }

    [Fact]
    public async Task PrivateTasks_OnlyReachTheOwnersWebhooks()
    {
        using var ada = await SignedInAsync("ada");
        using var bob = await SignedInAsync("bob");
        await AddHookAsync(ada, "ada");
        await AddHookAsync(bob, "bob");

        await ada.PostAsJsonAsync(Tasks, new { title = "ada's secret" });
        await _app.CreateClient().PostAsJsonAsync(Tasks, new { title = "public" });
        // Events are handled in order, so after the public one the private one is done too.
        var calls = await _receiver.WaitForAsync(3);

        Assert.Equal(3, calls.Length);
        var bobs = Assert.Single(calls, c => c.Url.Contains("bob."));
        Assert.DoesNotContain("secret", Encoding.UTF8.GetString(bobs.Body));
    }

    [Fact]
    public async Task EachChange_SendsItsEvent_ToSubscribersOnly()
    {
        using var ada = await SignedInAsync("ada");
        await AddHookAsync(ada, "all");
        var created = await ReadAsync<TaskItem>(await ada.PostAsJsonAsync(Tasks, new { title = "t" }));
        var url = $"{Tasks}/{created.Id}";

        await ada.PatchAsJsonAsync(url, new { title = "renamed" });
        await ada.PatchAsJsonAsync(url, new { status = "Done" });
        await ada.DeleteAsync(url);
        await ada.PostAsync($"{url}/restore", null);
        await ada.PatchAsJsonAsync($"{Tasks}/bulk", new { ids = new[] { created.Id }, priority = "High" });

        Assert.Equal(
            ["task.created", "task.updated", "task.completed", "task.deleted", "task.restored", "task.updated"],
            (await _receiver.WaitForAsync(6)).Select(c => c.Event));
    }

    [Fact]
    public async Task OtherEvents_AreNotSent()
    {
        using var ada = await SignedInAsync("ada");
        await AddHookAsync(ada, "done-only", WebhookEvents.Completed);
        var created = await ReadAsync<TaskItem>(await ada.PostAsJsonAsync(Tasks, new { title = "t" }));

        await ada.PatchAsJsonAsync($"{Tasks}/{created.Id}", new { status = "Done" });

        Assert.Equal(WebhookEvents.Completed, Assert.Single(await _receiver.WaitForAsync(1)).Event);
    }

    [Fact]
    public async Task Test_ReportsTheResultAndLogsIt()
    {
        using var ada = await SignedInAsync("ada");
        var hook = await ReadAsync<CreatedWebhookResponse>(await AddHookAsync(ada, "ada"));
        _receiver.Answer = HttpStatusCode.Found;

        var delivery = await ReadAsync<DeliveryResponse>(await ada.PostAsync($"{Hooks}/{hook.Id}/test", null));

        Assert.Equal(("failed", 302), (delivery.Status, delivery.StatusCode));
        var log = await ada.GetFromJsonAsync<List<DeliveryResponse>>($"{Hooks}/deliveries", Json);
        Assert.Equal(delivery.Id, Assert.Single(log!).Id);
    }

    [Fact]
    public async Task Secret_IsOnlyReturnedOnCreation()
    {
        using var ada = await SignedInAsync("ada");

        var created = await (await AddHookAsync(ada, "ada")).Content.ReadAsStringAsync();
        var listed = await ada.GetStringAsync(Hooks);

        Assert.Contains(Secret, created);
        Assert.DoesNotContain(Secret, listed);
    }

    [Fact]
    public async Task Webhooks_BelongToTheirOwner()
    {
        using var ada = await SignedInAsync("ada");
        using var bob = await SignedInAsync("bob");
        var hook = await ReadAsync<CreatedWebhookResponse>(await AddHookAsync(ada, "ada"));
        await ada.PostAsync($"{Hooks}/{hook.Id}/test", null);
        var anonymous = _app.CreateClient();

        foreach (var client in new[] { bob, anonymous })
        {
            Assert.Equal("[]", await client.GetStringAsync(Hooks));
            Assert.Equal("[]", await client.GetStringAsync($"{Hooks}/deliveries"));
        }

        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"{Hooks}/{hook.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PostAsync($"{Hooks}/{hook.Id}/test", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AddHookAsync(anonymous, "anon")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync($"{Hooks}/{hook.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ada.DeleteAsync($"{Hooks}/{hook.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("ftp://example.com/x")]
    [InlineData("http://localhost/x")]
    [InlineData("http://127.0.0.1/x")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://[::1]/x")]
    [InlineData("https://user:pass@example.com/x")]
    [InlineData("not a url")]
    public async Task UnsafeUrls_AreRejected(string url)
    {
        using var ada = await SignedInAsync("ada");

        var response = await ada.PostAsJsonAsync(Hooks, new { name = "x", url, events = new[] { "task.created" } });

        await AssertValidationErrorAsync(response, "url");
    }

    [Fact]
    public async Task UnknownEventsAndTooManyWebhooks_AreRefused()
    {
        using var ada = await SignedInAsync("ada");
        await AssertValidationErrorAsync(await AddHookAsync(ada, "x", "task.exploded"), "events");

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await AddHookAsync(ada, $"h{i}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Conflict, (await AddHookAsync(ada, "one-more")).StatusCode);
    }
}
