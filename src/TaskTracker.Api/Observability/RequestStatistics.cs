namespace TaskTracker.Api.Observability;

public record RequestEntry(
    DateTime Timestamp, string Method, string Path, int Status, double DurationMs, string CorrelationId);

public record LatencySummary(double Avg, double P95);

public record RequestSummary(
    long TotalRequests,
    long TotalRateLimited,
    LatencySummary LatencyMs,
    IReadOnlyDictionary<string, long> ByStatus,
    IReadOnlyList<RequestEntry> RecentLogs);

// A small in-memory window over the latest requests. Prometheus (/metrics) remains the source
// for monitoring; this only feeds the console and starts empty after a restart.
public sealed class RequestStatistics
{
    private const int LatencyWindow = 500;
    private const int RecentCount = 30;

    private readonly Lock _gate = new();
    private readonly Queue<double> _latencies = new();
    private readonly Queue<RequestEntry> _recent = new();
    private readonly SortedDictionary<string, long> _byStatus = [];
    private long _total;
    private long _rateLimited;

    public void Record(RequestEntry entry)
    {
        lock (_gate)
        {
            _total++;
            if (entry.Status == StatusCodes.Status429TooManyRequests)
            {
                _rateLimited++;
            }

            var statusClass = $"{entry.Status / 100}xx";
            _byStatus[statusClass] = _byStatus.GetValueOrDefault(statusClass) + 1;

            Push(_latencies, entry.DurationMs, LatencyWindow);
            Push(_recent, entry, RecentCount);
        }
    }

    public RequestSummary Summarize()
    {
        lock (_gate)
        {
            var sorted = _latencies.Order().ToArray();
            var latency = sorted.Length == 0
                ? new LatencySummary(0, 0)
                : new LatencySummary(
                    Math.Round(sorted.Average(), 2),
                    sorted[(int)Math.Ceiling(sorted.Length * 0.95) - 1]);

            return new RequestSummary(
                _total, _rateLimited, latency, new Dictionary<string, long>(_byStatus), _recent.Reverse().ToArray());
        }
    }

    private static void Push<T>(Queue<T> queue, T item, int capacity)
    {
        queue.Enqueue(item);
        if (queue.Count > capacity)
        {
            queue.Dequeue();
        }
    }
}
