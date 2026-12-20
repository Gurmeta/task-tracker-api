using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace TaskTracker.Tests;

// Health checks, correlation ids, metrics, security headers and rate limiting.
public class OperationsTests : ApiTestBase
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoints_AreHealthy(string path)
    {
        var response = await Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task WhenTheDatabaseIsGone_TheApiIsAliveButNotReady()
    {
        Factory.DeleteDatabase();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Client.GetAsync("/health/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/health/live")).StatusCode);
    }

    private async Task<(string Header, HttpResponseMessage Response)> SendWithIdAsync(string path, string? id)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (id is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", id);
        }

        var response = await Client.SendAsync(request);
        return (response.Headers.GetValues("X-Correlation-Id").Single(), response);
    }

    [Fact]
    public async Task CorrelationId_IsEchoedAndIncludedInErrors()
    {
        var (header, response) = await SendWithIdAsync($"{Tasks}/999", "my-request.1");

        Assert.Equal("my-request.1", header);
        Assert.Equal("my-request.1", (await ReadJsonAsync(response)).GetProperty("correlationId").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("has spaces")]
    [InlineData("<script>")]
    public async Task CorrelationId_IsGeneratedWhenMissingOrUnsafe(string? id)
    {
        var (header, _) = await SendWithIdAsync(Tasks, id);

        Assert.NotEqual(id, header);
        Assert.Matches("^[a-f0-9]{32}$", header);
    }

    [Fact]
    public async Task ValidationErrors_AlsoCarryTheCorrelationId()
    {
        var response = await Client.PostAsJsonAsync(Tasks, new { title = "" });

        Assert.Equal(
            response.Headers.GetValues("X-Correlation-Id").Single(),
            (await ReadJsonAsync(response)).GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Responses_HaveSecurityHeaders()
    {
        var response = await Client.GetAsync(Tasks);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Metrics_ReportRequestsInPrometheusFormat()
    {
        await Client.GetAsync(Tasks);

        var metrics = await Client.GetStringAsync("/metrics");

        Assert.Contains("http_server_request_duration_seconds_count", metrics);
        Assert.Contains("http_route=\"/api/v1/tasks", metrics);
    }

    [Fact]
    public async Task RateLimit_Returns429ProblemWithRetryAfter_ButNeverBlocksProbes()
    {
        using var limited = Factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:PermitLimit", "2"));
        using var client = limited.CreateClient();
        await client.GetAsync(Tasks);
        await client.GetAsync(Tasks);

        var rejected = await client.GetAsync(Tasks);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.InRange(rejected.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/metrics")).StatusCode);
    }

    [Fact]
    public async Task RateLimit_OfZero_TurnsTheLimitOff()
    {
        using var unlimited = Factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:PermitLimit", "0"));
        using var client = unlimited.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Tasks)).StatusCode);
        }
    }
}
