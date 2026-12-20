using System.Diagnostics.Metrics;

namespace TaskTracker.Api.Observability;

// Business metrics. ASP.NET Core already reports the technical ones (requests, duration, errors).
public sealed class TaskMetrics
{
    public const string MeterName = "TaskTracker.Api";

    private readonly Counter<long> _changes;

    public TaskMetrics(IMeterFactory meterFactory) =>
        _changes = meterFactory.Create(MeterName)
            .CreateCounter<long>("tasktracker.task.changes", description: "Changes made to tasks, by kind.");

    public void RecordChange(string action, int count = 1) =>
        _changes.Add(count, new KeyValuePair<string, object?>("action", action));
}
