using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TaskTracker.Api.Observability;

// The id of the current request. Scoped, so anything that handles the request can ask for it.
public sealed class CorrelationContext
{
    public string? Id { get; set; }
}

// Gives every request an id that appears in the response, in the logs, in error bodies and in the
// task history, so one request can be followed through all of them. Also writes the request log.
public sealed partial class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";

    // The header comes from the client and ends up in the logs, so only harmless characters are accepted.
    [GeneratedRegex(@"\A[a-zA-Z0-9._-]{1,64}\z")]
    private static partial Regex SafeId { get; }

    public async Task InvokeAsync(HttpContext context, CorrelationContext correlation, RequestStatistics statistics)
    {
        var incoming = context.Request.Headers[HeaderName].ToString();
        var id = SafeId.IsMatch(incoming)
            ? incoming
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        correlation.Id = id;

        // OnStarting, because the exception handler clears the headers that were set before it.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = id;
            return Task.CompletedTask;
        });

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id });
        var started = Stopwatch.GetTimestamp();
        await next(context);

        // Probes and scrapes arrive every few seconds and would bury the interesting lines.
        if (!context.Request.Path.StartsWithSegments("/health") && !context.Request.Path.StartsWithSegments("/metrics"))
        {
            // ToUriComponent keeps the path percent-encoded, so it cannot contain line breaks.
            var path = context.Request.Path.ToUriComponent();
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            LogRequest(context.Request.Method, path, context.Response.StatusCode, elapsed, id);

            // Static files of the console have no endpoint and would hide the API traffic.
            if (context.GetEndpoint() is not null)
            {
                statistics.Record(new RequestEntry(
                    DateTime.UtcNow, context.Request.Method, path, context.Response.StatusCode,
                    Math.Round(elapsed, 2), id));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "{Method} {Path} responded {StatusCode} in {ElapsedMs:0.0} ms (correlation id {CorrelationId})")]
    private partial void LogRequest(string method, string path, int statusCode, double elapsedMs, string correlationId);
}
