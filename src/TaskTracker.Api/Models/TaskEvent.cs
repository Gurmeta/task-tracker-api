namespace TaskTracker.Api.Models;

public enum TaskEventAction
{
    Created,
    Updated,
    Deleted,
    Restored,
    Purged
}

// One entry of the history: what happened to a task, when and in which request.
public class TaskEvent
{
    public int Id { get; set; }
    public int TaskId { get; set; }

    // Null for Purged: a permanent delete also removes the title from the history.
    public string? TaskTitle { get; set; }
    public TaskEventAction Action { get; set; }
    public List<FieldChange> Changes { get; set; } = [];
    public DateTime Timestamp { get; set; }
    public string? CorrelationId { get; set; }
}

public class FieldChange
{
    public string Field { get; set; } = string.Empty;
    public string? From { get; set; }
    public string? To { get; set; }
}
