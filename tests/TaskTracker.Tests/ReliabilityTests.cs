using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// ETag and If-Match, Idempotency-Key, soft delete, history and bulk operations.
public class ReliabilityTests : ApiTestBase
{
    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, object? body = null, string? ifMatch = null, string? key = null)
    {
        var request = new HttpRequestMessage(method, Tasks + path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        if (key is not null) request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        return Client.SendAsync(request);
    }

    private async Task<List<TaskEvent>> HistoryAsync(int id) =>
        (await Client.GetFromJsonAsync<List<TaskEvent>>($"{Tasks}/{id}/history", Json))!;

    // --- ETag and If-Match ---

    [Fact]
    public async Task ETag_FollowsTheVersion()
    {
        var created = await SendAsync(HttpMethod.Post, "", new { title = "x" });
        Assert.Equal("\"v1\"", created.Headers.ETag?.Tag);

        var patched = await SendAsync(HttpMethod.Patch, "/1", new { status = "Done" });
        Assert.Equal("\"v2\"", patched.Headers.ETag?.Tag);
        Assert.Equal("\"v2\"", (await Client.GetAsync($"{Tasks}/1")).Headers.ETag?.Tag);
    }

    [Theory]
    [InlineData("\"v1\"", HttpStatusCode.OK)]
    [InlineData("\"v9\", \"v1\"", HttpStatusCode.OK)]
    [InlineData("*", HttpStatusCode.OK)]
    [InlineData("\"v2\"", HttpStatusCode.PreconditionFailed)]
    [InlineData("W/\"v1\"", HttpStatusCode.PreconditionFailed)]
    [InlineData("v1", HttpStatusCode.PreconditionFailed)] // without quotes it is not a valid ETag
    public async Task IfMatch_DecidesWhetherTheChangeIsMade(string ifMatch, HttpStatusCode expected)
    {
        await CreateAsync("original");

        var response = await SendAsync(HttpMethod.Patch, "/1", new { title = "changed" }, ifMatch);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal([expected == HttpStatusCode.OK ? "changed" : "original"], await TitlesAsync(""));
    }

    [Fact]
    public async Task StaleIfMatch_AlsoProtectsPutDeleteAndRestore()
    {
        await CreateAsync("x");

        var put = await SendAsync(HttpMethod.Put, "/1", new { title = "y", status = "Todo" }, "\"v5\"");
        var delete = await SendAsync(HttpMethod.Delete, "/1", ifMatch: "\"v5\"");
        Assert.Equal(HttpStatusCode.PreconditionFailed, put.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, delete.StatusCode);

        await SendAsync(HttpMethod.Delete, "/1");
        var restore = await SendAsync(HttpMethod.Post, "/1/restore", ifMatch: "\"v1\"");
        Assert.Equal(HttpStatusCode.PreconditionFailed, restore.StatusCode);
    }

    [Fact]
    public async Task SimultaneousChangesWithTheSameIfMatch_OnlyOneWins()
    {
        await CreateAsync("x");

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            SendAsync(HttpMethod.Patch, "/1", new { title = $"writer {i}" }, "\"v1\"")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.PreconditionFailed));
    }

    [Fact]
    public async Task SimultaneousChangesWithoutIfMatch_AreAllApplied()
    {
        await CreateAsync("x");

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(i =>
            SendAsync(HttpMethod.Patch, "/1", new { title = $"writer {i}" })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(9, (await Client.GetFromJsonAsync<TaskItem>($"{Tasks}/1", Json))!.Version);
    }

    // --- Idempotency-Key ---

    [Fact]
    public async Task SameKeyAndBody_ReplaysTheOriginalResponse()
    {
        var body = new { title = "once", tags = new[] { "a" } };
        var first = await SendAsync(HttpMethod.Post, "", body, key: "k1");
        await SendAsync(HttpMethod.Patch, "/1", new { title = "changed later" });

        var second = await SendAsync(HttpMethod.Post, "", body, key: "k1");

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.False(first.Headers.Contains("X-Idempotency-Replayed"));
        Assert.Equal("true", second.Headers.GetValues("X-Idempotency-Replayed").Single());
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(first.Headers.ETag, second.Headers.ETag);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Single(await TitlesAsync(""));
    }

    [Fact]
    public async Task SameKeyWithAnotherBody_Returns422()
    {
        await SendAsync(HttpMethod.Post, "", new { title = "one" }, key: "k1");

        var response = await SendAsync(HttpMethod.Post, "", new { title = "two" }, key: "k1");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(["one"], await TitlesAsync(""));
    }

    [Fact]
    public async Task SimultaneousRetries_CreateOneTask()
    {
        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(_ =>
            SendAsync(HttpMethod.Post, "", new { title = "once" }, key: "same")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(7, responses.Count(r => r.Headers.Contains("X-Idempotency-Replayed")));
        Assert.Single(await TitlesAsync(""));
    }

    [Fact]
    public async Task InvalidKey_Returns400() =>
        await AssertValidationErrorAsync(
            await SendAsync(HttpMethod.Post, "", new { title = "x" }, key: new string('k', 129)), "Idempotency-Key");

    // --- Soft delete and restore ---

    [Fact]
    public async Task DeletedTask_IsHiddenUntilItIsRestored()
    {
        await CreateAsync("x");
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, "/1")).StatusCode);

        Assert.Empty(await TitlesAsync(""));
        Assert.Equal(["x"], await TitlesAsync("?includeDeleted=true"));
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"{Tasks}/1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"{Tasks}/1?includeDeleted=true")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Patch, "/1", new { title = "y" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Delete, "/1")).StatusCode);
        var stats = (await Client.GetFromJsonAsync<TaskStats>($"{Tasks}/stats", Json))!;
        Assert.Equal((0, 1), (stats.Total, stats.Deleted));

        var restored = await SendAsync(HttpMethod.Post, "/1/restore");

        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Null((await ReadAsync<TaskItem>(restored)).DeletedAt);
        Assert.Equal(["x"], await TitlesAsync(""));
    }

    [Fact]
    public async Task Restore_OfATaskThatIsNotDeleted_Returns409AndOfAnUnknownOne404()
    {
        await CreateAsync("x");

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/1/restore")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, "/99/restore")).StatusCode);
    }

    [Fact]
    public async Task PermanentDelete_RemovesEveryCopyOfTheContent()
    {
        await SendAsync(HttpMethod.Post, "", new { title = "secret" }, key: "k1");
        await SendAsync(HttpMethod.Patch, "/1", new { title = "secret 2" });
        await SendAsync(HttpMethod.Delete, "/1");

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, "/1?permanent=true")).StatusCode);

        Assert.Empty(await TitlesAsync("?includeDeleted=true"));
        Assert.Equal(TaskEventAction.Purged, Assert.Single(await HistoryAsync(1)).Action);
        Assert.DoesNotContain("secret", await Client.GetStringAsync("/api/v1/events"));
        var retry = await SendAsync(HttpMethod.Post, "", new { title = "another" }, key: "k1");
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode); // the stored response is gone as well
    }

    // --- History ---

    [Fact]
    public async Task History_RecordsWhatChangedAndInWhichRequest()
    {
        await CreateAsync(new { title = "x", tags = new[] { "a" } });
        var patch = await SendAsync(
            HttpMethod.Patch, "/1", new { title = "x", status = "Done", tags = new[] { "a", "b" } });

        var history = await HistoryAsync(1);

        Assert.Equal([TaskEventAction.Updated, TaskEventAction.Created], history.Select(e => e.Action));
        Assert.Equal(patch.Headers.GetValues("X-Correlation-Id").Single(), history[0].CorrelationId);
        Assert.Equal(
            [("status", "Todo", "Done"), ("tags", "a", "a, b")], // the title was sent but did not change
            history[0].Changes.OrderBy(c => c.Field).Select(c => (c.Field, c.From, c.To)));
    }

    [Fact]
    public async Task History_OfAnUnknownTask_Returns404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"{Tasks}/99/history")).StatusCode);

    [Fact]
    public async Task Events_ListAllTasksNewestFirst()
    {
        await CreateAsync("one");
        await CreateAsync("two");

        var events = (await Client.GetFromJsonAsync<List<TaskEvent>>("/api/v1/events?limit=1", Json))!;

        Assert.Equal("two", Assert.Single(events).TaskTitle);
        await AssertValidationErrorAsync(await Client.GetAsync("/api/v1/events?limit=0"), "limit");
        await AssertValidationErrorAsync(await Client.GetAsync($"{Tasks}/1/history?limit=101"), "limit");
    }

    // --- Bulk operations ---

    [Fact]
    public async Task BulkUpdate_ChangesTheFoundTasksAndReportsTheOthers()
    {
        await CreateAsync(new { title = "one", tags = new[] { "a" } });
        await CreateAsync("two");

        var response = await SendAsync(HttpMethod.Patch, "/bulk",
            new { ids = new[] { 1, 2, 2, 99 }, status = "Done", addTags = new[] { "A", "b" } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await ReadAsync<BulkUpdateResponse>(response);
        Assert.Equal(2, result.UpdatedCount);
        Assert.Equal([99], result.NotFoundIds);
        Assert.All(result.Tasks, t => Assert.NotNull(t.CompletedAt));
        Assert.Equal(["a", "b"], result.Tasks[0].Tags);
        Assert.Equal(2, (await HistoryAsync(1)).Count);
    }

    [Fact]
    public async Task BulkUpdate_ThatWouldExceedTheTagLimit_ChangesNothing()
    {
        await CreateAsync("one");
        await CreateAsync(new { title = "full", tags = Enumerable.Range(1, 10).Select(i => $"t{i}") });

        var response = await SendAsync(HttpMethod.Patch, "/bulk",
            new { ids = new[] { 1, 2 }, status = "Done", addTags = new[] { "extra" } });

        await AssertValidationErrorAsync(response, "addTags");
        Assert.Empty(await TitlesAsync("?status=Done"));
        Assert.Single(await HistoryAsync(1));
    }

    [Fact]
    public async Task BulkDelete_IsSoftUnlessPermanentIsAsked()
    {
        await CreateAsync("one");
        await CreateAsync("two");

        var soft = await ReadAsync<BulkDeleteResponse>(
            await SendAsync(HttpMethod.Delete, "/bulk", new { ids = new[] { 1, 2 } }));
        Assert.Equal((2, false), (soft.DeletedCount, soft.Permanent));
        Assert.Equal(2, (await TitlesAsync("?includeDeleted=true")).Length);

        await SendAsync(HttpMethod.Delete, "/bulk", new { ids = new[] { 1 }, permanent = true });
        Assert.Equal(["two"], await TitlesAsync("?includeDeleted=true"));
    }

    public static TheoryData<string, string> InvalidBulkBodies => new()
    {
        { """{"status":"Done"}""", "ids" },
        { """{"ids":[],"status":"Done"}""", "ids" },
        { JsonSerializer.Serialize(new { ids = Enumerable.Range(1, 101), status = "Done" }), "ids" },
        { """{"ids":[1]}""", "" }
    };

    [Theory]
    [MemberData(nameof(InvalidBulkBodies))]
    public async Task BulkUpdate_InvalidBody_Returns400(string body, string field) =>
        await AssertValidationErrorAsync(
            await SendAsync(HttpMethod.Patch, "/bulk", JsonSerializer.Deserialize<JsonElement>(body)), field);

    [Fact]
    public async Task Metrics_CountTaskChanges()
    {
        await CreateAsync("x");

        Assert.Matches("tasktracker_task_changes_total\\{[^}]*action=\"created\"[^}]*\\} [1-9]",
            await Client.GetStringAsync("/metrics"));
    }
}
