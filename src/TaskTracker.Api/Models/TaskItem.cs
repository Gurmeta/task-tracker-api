namespace TaskTracker.Api.Models;

public enum TaskItemStatus
{
    Todo,
    InProgress,
    Done
}

// Declared from least to most urgent: the numeric value is the sort order.
public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public List<string> Tags { get; set; } = [];
    public string? Assignee { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Set by a soft delete. Such tasks are hidden unless they are asked for explicitly.
    public DateTime? DeletedAt { get; set; }

    // Grows by one with every change. Clients see it as the ETag.
    public int Version { get; set; } = 1;

    // The user who created the task while signed in. Null means the task is public.
    public string? OwnerId { get; set; }
}
