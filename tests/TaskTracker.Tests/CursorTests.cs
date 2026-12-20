using System.Net.Http.Json;
using System.Text;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

public class CursorTests : ApiTestBase
{
    // Ties, missing due dates and different priorities, so every sort has equal values to break.
    private async Task SeedAsync()
    {
        object[] bodies =
        [
            new { title = "b", priority = "High", dueDate = "2030-01-01T00:00:00Z" },
            new { title = "a", priority = "Low" },
            new { title = "b", priority = "High", dueDate = "2030-01-01T00:00:00Z" },
            new { title = "Ж", priority = "Critical" },
            new { title = "c", priority = "Low", dueDate = "2029-01-01T00:00:00Z" },
            new { title = "a", priority = "Medium", dueDate = "2031-01-01T00:00:00Z" },
            new { title = "d" }
        ];
        foreach (var body in bodies)
        {
            await CreateAsync(body);
        }

        await Client.PatchAsJsonAsync($"{Tasks}/2", new { status = "Done" });
    }

    private async Task<(List<int> Ids, string? Next)> PageAsync(string query)
    {
        var response = await Client.GetAsync(Tasks + query);
        response.EnsureSuccessStatusCode();
        var ids = (await ReadAsync<List<TaskItem>>(response)).Select(t => t.Id).ToList();
        return (ids, response.Headers.TryGetValues("X-Next-Cursor", out var values) ? values.Single() : null);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("createdAt")]
    [InlineData("updatedAt")]
    [InlineData("dueDate")]
    [InlineData("title")]
    [InlineData("priority")]
    public async Task FollowingTheCursor_GivesTheSameListAsOneBigPage(string sort)
    {
        await SeedAsync();

        foreach (var order in new[] { "asc", "desc" })
        {
            var (expected, _) = await PageAsync($"?sort={sort}&order={order}");

            var walked = new List<int>();
            string? cursor = null;
            do
            {
                var (ids, next) = await PageAsync(
                    $"?sort={sort}&order={order}&limit=2" + (cursor is null ? "" : $"&cursor={cursor}"));
                walked.AddRange(ids);
                cursor = next;
            } while (cursor is not null && walked.Count < 50);

            Assert.Equal(expected, walked);
        }
    }

    [Fact]
    public async Task Cursor_DoesNotSkipTasksWhenAnEarlierOneIsDeleted()
    {
        await SeedAsync();
        var (first, next) = await PageAsync("?limit=3");
        Assert.Equal([1, 2, 3], first);

        await Client.DeleteAsync($"{Tasks}/1");

        Assert.Equal([4, 5, 6], (await PageAsync($"?limit=3&cursor={next}")).Ids);
        Assert.Equal([5, 6, 7], (await PageAsync("?limit=3&offset=3")).Ids); // offset loses task 4
    }

    [Fact]
    public async Task LastPage_HasNoNextCursor()
    {
        await SeedAsync();

        Assert.Null((await PageAsync("?limit=7")).Next);
        Assert.NotNull((await PageAsync("?limit=6")).Next);
    }

    [Theory]
    [InlineData("not-base64!")]
    [InlineData("")]
    [InlineData("bnVsbA")] // null
    public async Task BrokenCursor_Returns400(string cursor) =>
        await AssertValidationErrorAsync(await Client.GetAsync($"{Tasks}?cursor={cursor}"), "cursor");

    [Fact]
    public async Task ForgedCursorWithAnUnusableValue_Returns400()
    {
        var forged = Convert.ToBase64String(Encoding.UTF8.GetBytes(
            """{"Sort":1,"Descending":false,"Value":"not a date","Id":1}""")).TrimEnd('=');

        await AssertValidationErrorAsync(await Client.GetAsync($"{Tasks}?sort=createdAt&cursor={forged}"), "cursor");
    }

    [Fact]
    public async Task CursorFromAnotherSortOrTogetherWithOffset_Returns400()
    {
        await SeedAsync();
        var (_, next) = await PageAsync("?limit=2");

        await AssertValidationErrorAsync(await Client.GetAsync($"{Tasks}?sort=title&cursor={next}"), "cursor");
        await AssertValidationErrorAsync(await Client.GetAsync($"{Tasks}?offset=1&cursor={next}"), "cursor");
    }
}
