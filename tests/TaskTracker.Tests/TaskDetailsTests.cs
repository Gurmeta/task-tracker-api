using System.Net;
using System.Net.Http.Json;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// Priority, tags, assignee, the filters on them, and the two addresses of the API.
public class TaskDetailsTests : ApiTestBase
{
    [Fact]
    public async Task Create_WithoutDetails_UsesDefaults()
    {
        var task = await CreateAsync("plain");

        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Empty(task.Tags);
        Assert.Null(task.Assignee);
    }

    [Fact]
    public async Task Create_NormalizesTagsAndAssignee()
    {
        var task = await CreateAsync(new
        {
            title = "x",
            priority = "Critical",
            tags = new[] { " Docs ", "docs", "API" },
            assignee = "  Elena "
        });

        Assert.Equal(TaskPriority.Critical, task.Priority);
        Assert.Equal(["docs", "api"], task.Tags);
        Assert.Equal("Elena", task.Assignee);
    }

    public static TheoryData<object, string> InvalidDetails => new()
    {
        { new { title = "x", tags = Enumerable.Range(1, 11).Select(i => $"t{i}") }, "tags" },
        { new { title = "x", tags = new[] { new string('a', 25) } }, "tags" },
        { new { title = "x", tags = new[] { " " } }, "tags" },
        { new { title = "x", tags = new string?[] { null } }, "tags" },
        { new { title = "x", assignee = new string('a', 65) }, "assignee" }
    };

    [Theory]
    [MemberData(nameof(InvalidDetails), DisableDiscoveryEnumeration = true)]
    public async Task Create_InvalidDetails_Returns400NamingTheField(object body, string field) =>
        await AssertValidationErrorAsync(await Client.PostAsJsonAsync(Tasks, body), field);

    [Fact]
    public async Task Create_UnknownPriority_Returns400()
    {
        var response = await Client.PostAsJsonAsync(Tasks, new { title = "x", priority = "Urgent" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ChangesOnlyTheSentDetails()
    {
        var task = await CreateAsync(new { title = "x", priority = "High", tags = new[] { "a" }, assignee = "Elena" });

        var patched = await ReadAsync<TaskItem>(
            await Client.PatchAsJsonAsync($"{Tasks}/{task.Id}", new { tags = new[] { "b" } }));

        Assert.Equal(["b"], patched.Tags);
        Assert.Equal(TaskPriority.High, patched.Priority);
        Assert.Equal("Elena", patched.Assignee);
    }

    [Fact]
    public async Task Put_ResetsOmittedDetails()
    {
        var task = await CreateAsync(new { title = "x", priority = "High", tags = new[] { "a" }, assignee = "Elena" });

        var updated = await ReadAsync<TaskItem>(
            await Client.PutAsJsonAsync($"{Tasks}/{task.Id}", new { title = "x", status = "Todo" }));

        Assert.Equal(TaskPriority.Medium, updated.Priority);
        Assert.Empty(updated.Tags);
        Assert.Null(updated.Assignee);
    }

    [Fact]
    public async Task Filters_ByPriorityTagAndAssignee()
    {
        await CreateAsync(new { title = "one", priority = "High", tags = new[] { "api", "docs" }, assignee = "Elena" });
        await CreateAsync(new { title = "two", priority = "High", tags = new[] { "apifox" }, assignee = "Elena B" });
        await CreateAsync("three");

        Assert.Equal(["one", "two"], await TitlesAsync("?priority=High"));
        Assert.Equal(["one"], await TitlesAsync("?tag=API")); // whole tag, any case; "apifox" does not match
        Assert.Equal(["one"], await TitlesAsync("?assignee=elena"));
        Assert.Empty(await TitlesAsync("?assignee=%25")); // % is not a wildcard
        Assert.Equal(["one"], await TitlesAsync("?priority=High&tag=docs&assignee=Elena"));
    }

    [Fact]
    public async Task Search_AlsoLooksInTagsAndAssignee()
    {
        await CreateAsync(new { title = "one", tags = new[] { "backend" } });
        await CreateAsync(new { title = "two", assignee = "Viktor" });

        Assert.Equal(["one"], await TitlesAsync("?search=BACK"));
        Assert.Equal(["two"], await TitlesAsync("?search=vik"));
    }

    [Fact]
    public async Task DueAfterAndDueBefore_FormARange()
    {
        foreach (var month in new[] { 1, 2, 3 })
        {
            await CreateAsync(new { title = $"m{month}", dueDate = $"2030-0{month}-15T00:00:00Z" });
        }

        Assert.Equal(["m2"], await TitlesAsync("?dueAfter=2030-02-01T00:00:00Z&dueBefore=2030-03-01T00:00:00Z"));
    }

    [Fact]
    public async Task Sort_ByPriority_OrdersByUrgencyAndNotByName()
    {
        foreach (var priority in new[] { "High", "Low", "Critical", "Medium" })
        {
            await CreateAsync(new { title = priority, priority });
        }

        Assert.Equal(["Critical", "High", "Medium", "Low"], await TitlesAsync("?sort=priority&order=desc"));
    }

    [Fact]
    public async Task Sort_ByUpdatedAt_FallsBackToTheCreationTime()
    {
        var first = await CreateAsync("first");
        await CreateAsync("second");
        await Client.PatchAsJsonAsync($"{Tasks}/{first.Id}", new { status = "Done" });

        Assert.Equal(["first", "second"], await TitlesAsync("?sort=updatedAt&order=desc"));
    }

    [Theory]
    [InlineData("/api/v1/tasks")]
    [InlineData("/tasks")]
    public async Task BothAddresses_ServeTheSameTasksAndPointBackToThemselves(string prefix)
    {
        var response = await Client.PostAsJsonAsync(prefix, new { title = "shared" });

        var task = await ReadAsync<TaskItem>(response);
        Assert.Equal($"{prefix}/{task.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync($"/api/v1/tasks/{task.Id}")).StatusCode);
    }
}
