using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;

namespace TaskTracker.Tests;

// The web console and what it needs from the server.
public class ConsoleTests : ApiTestBase
{
    [Fact]
    public async Task Root_ServesTheConsoleWithAPolicyThatAllowsOnlyItsOwnFiles()
    {
        var response = await Client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self';", policy);
        Assert.DoesNotContain("unsafe-inline", policy);

        // The policy forbids inline scripts and other origins, so the page must not use them.
        var html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotMatch(new Regex(@"<script(?![^>]*\bsrc=)"), html);
        Assert.DoesNotContain("https://fonts.", html);
    }

    [Theory]
    [InlineData("/app.js")]
    [InlineData("/styles.css")]
    public async Task ConsoleFiles_AreServed(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(path)).StatusCode);

    [Fact]
    public async Task ApiResponses_KeepTheStrictPolicy()
    {
        var response = await Client.GetAsync(Tasks);

        Assert.Equal(
            "default-src 'none'; frame-ancestors 'none'",
            response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task ApiDescription_IsAlsoServedInProduction()
    {
        using var production = Factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var client = production.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
    }

    [Fact]
    public async Task MetricsSummary_DescribesRecentApiTrafficWithoutTheConsoleFiles()
    {
        await Client.GetAsync("/app.js");
        await Client.GetAsync($"{Tasks}/999");

        var summary = await ReadJsonAsync(await Client.GetAsync("/api/v1/metrics/summary"));

        Assert.Equal(1, summary.GetProperty("totalRequests").GetInt64());
        Assert.Equal(1, summary.GetProperty("byStatus").GetProperty("4xx").GetInt64());
        var entry = Assert.Single(summary.GetProperty("recentLogs").EnumerateArray());
        Assert.Equal($"{Tasks}/999", entry.GetProperty("path").GetString());
    }
}
