using System.Net;
using System.Net.Http.Json;
using System.Text;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// PATCH with application/merge-patch+json, where null clears a property.
public class MergePatchTests : ApiTestBase
{
    private Task<TaskItem> CreateFullAsync() => CreateAsync(new
    {
        title = "full",
        description = "text",
        dueDate = DateTime.UtcNow.AddDays(1),
        tags = new[] { "a" },
        assignee = "Ada"
    });

    private Task<HttpResponseMessage> PatchAsync(int id, string json, string type = "application/merge-patch+json") =>
        Client.PatchAsync($"{Tasks}/{id}", new StringContent(json, Encoding.UTF8, type));

    [Fact]
    public async Task Null_ClearsOptionalProperties()
    {
        var task = await CreateFullAsync();

        var response = await PatchAsync(task.Id, """{"description":null,"dueDate":null,"tags":null,"assignee":null}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await ReadAsync<TaskItem>(response);
        Assert.Null(changed.Description);
        Assert.Null(changed.DueDate);
        Assert.Null(changed.Assignee);
        Assert.Empty(changed.Tags);
        Assert.Equal("full", changed.Title);
    }

    [Fact]
    public async Task PropertiesThatAreNotSent_AreKept()
    {
        var task = await CreateFullAsync();

        var changed = await ReadAsync<TaskItem>(await PatchAsync(task.Id, """{"dueDate":null}"""));

        Assert.Null(changed.DueDate);
        Assert.Equal("text", changed.Description);
        Assert.Equal(["a"], changed.Tags);
    }

    [Fact]
    public async Task PlainJson_StillIgnoresNull()
    {
        var task = await CreateFullAsync();

        var changed = await ReadAsync<TaskItem>(
            await PatchAsync(task.Id, """{"description":null,"status":"Done"}""", "application/json"));

        Assert.Equal("text", changed.Description);
    }

    [Theory]
    [InlineData("title")]
    [InlineData("status")]
    [InlineData("priority")]
    public async Task RequiredProperties_CannotBeRemoved(string field)
    {
        var task = await CreateFullAsync();

        var response = await PatchAsync(task.Id, $$"""{"{{field}}":null}""");

        await AssertValidationErrorAsync(response, field);
    }
}
