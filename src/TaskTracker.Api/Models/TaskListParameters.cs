using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;

namespace TaskTracker.Api.Models;

// The query string of GET /tasks. The names are spelled out so that the OpenAPI
// document shows them in camelCase, like the JSON bodies.
public record TaskListParameters
{
    public const int DefaultLimit = 100;
    public const int MaxLimit = 500;
    public const int MaxSearchLength = 100;

    [FromQuery(Name = "status")]
    public TaskItemStatus? Status { get; init; }

    [FromQuery(Name = "priority")]
    public TaskPriority? Priority { get; init; }

    [FromQuery(Name = "tag"), Description("Only tasks with this tag (case-insensitive).")]
    public string? Tag { get; init; }

    [FromQuery(Name = "assignee"), Description("Only tasks of this assignee (case-insensitive).")]
    public string? Assignee { get; init; }

    [FromQuery(Name = "search"), Description("Text in the title, description, assignee or tags (case-insensitive).")]
    public string? Search { get; init; }

    [FromQuery(Name = "overdue"), Description("true: past due date and not Done.")]
    public bool? Overdue { get; init; }

    [FromQuery(Name = "dueBefore")]
    public DateTime? DueBefore { get; init; }

    [FromQuery(Name = "dueAfter")]
    public DateTime? DueAfter { get; init; }

    [FromQuery(Name = "sort"), Description("id (default), createdAt, updatedAt, dueDate, title or priority.")]
    public string? Sort { get; init; }

    [FromQuery(Name = "order"), Description("asc (default) or desc.")]
    public string? Order { get; init; }

    [FromQuery(Name = "limit"), Description("Page size, 1 to 500 (default 100).")]
    public int? Limit { get; init; }

    [FromQuery(Name = "offset"), Description("Number of tasks to skip (default 0).")]
    public int? Offset { get; init; }

    [FromQuery(Name = "cursor"), Description("X-Next-Cursor of the previous page. Replaces offset; keep sort and order unchanged.")]
    public string? Cursor { get; init; }

    [FromQuery(Name = "includeDeleted"), Description("true: also return soft-deleted tasks.")]
    public bool? IncludeDeleted { get; init; }

    // Checks the values that the type system cannot and builds the query for the store.
    public bool TryBuildQuery(out TaskQuery query, out Dictionary<string, string[]> errors)
    {
        errors = [];

        var limit = Limit ?? DefaultLimit;
        if (limit is < 1 or > MaxLimit)
        {
            errors["limit"] = [$"limit must be between 1 and {MaxLimit}."];
        }

        var offset = Offset ?? 0;
        if (offset < 0)
        {
            errors["offset"] = ["offset must be 0 or greater."];
        }

        var sort = TaskSortField.Id;
        if (Sort is not null && (!Enum.TryParse(Sort, ignoreCase: true, out sort) || !Enum.IsDefined(sort)))
        {
            errors["sort"] = ["sort must be one of: id, createdAt, updatedAt, dueDate, title, priority."];
        }

        var descending = string.Equals(Order, "desc", StringComparison.OrdinalIgnoreCase);
        if (Order is not null && !descending && !Order.Equals("asc", StringComparison.OrdinalIgnoreCase))
        {
            errors["order"] = ["order must be asc or desc."];
        }

        if (Search is { Length: > MaxSearchLength })
        {
            errors["search"] = [$"search must be at most {MaxSearchLength} characters."];
        }

        TaskCursor? cursor = null;
        if (Cursor is not null)
        {
            if (Offset is not null)
            {
                errors["cursor"] = ["Use either cursor or offset, not both."];
            }
            else if (!TaskCursor.TryDecode(Cursor, out cursor))
            {
                errors["cursor"] = ["cursor is not valid. Use the X-Next-Cursor value of the previous page."];
            }
            else if (cursor!.Sort != sort || cursor.Descending != descending)
            {
                errors["cursor"] = ["cursor belongs to a list with a different sort or order."];
            }
        }

        query = new TaskQuery(
            Status, Search, Overdue ?? false, DueBefore, sort, descending, limit, offset,
            DueAfter, Priority, Tag, Assignee, cursor, IncludeDeleted ?? false);
        return errors.Count == 0;
    }
}
