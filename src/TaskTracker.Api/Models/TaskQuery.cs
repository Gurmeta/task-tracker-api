namespace TaskTracker.Api.Models;

public enum TaskSortField
{
    Id,
    CreatedAt,
    UpdatedAt,
    DueDate,
    Title,
    Priority
}

// Everything GET /tasks can filter, sort and page by.
public record TaskQuery(
    TaskItemStatus? Status = null,
    string? Search = null,
    bool Overdue = false,
    DateTime? DueBefore = null,
    TaskSortField Sort = TaskSortField.Id,
    bool Descending = false,
    int Limit = 100,
    int Offset = 0,
    DateTime? DueAfter = null,
    TaskPriority? Priority = null,
    string? Tag = null,
    string? Assignee = null,
    TaskCursor? Cursor = null);

public record PriorityCounts(int Low, int Medium, int High, int Critical);

public record TaskStats(int Total, int Todo, int InProgress, int Done, int Overdue, PriorityCounts ByPriority);
