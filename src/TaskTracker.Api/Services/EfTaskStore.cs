using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Services;

public class EfTaskStore(AppDbContext db) : ITaskStore
{
    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery query, CancellationToken ct) =>
        await Sort(After(Filter(query), query.Cursor), query).Skip(query.Offset).Take(query.Limit).ToListAsync(ct);

    public async Task<int> CountAsync(TaskQuery query, CancellationToken ct) =>
        await Filter(query).CountAsync(ct);

    public async Task<TaskStats> GetStatsAsync(CancellationToken ct)
    {
        var byStatus = await db.Tasks.AsNoTracking()
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Count(TaskItemStatus status) => byStatus.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        var now = DateTime.UtcNow;
        var overdue = await db.Tasks.AsNoTracking()
            .CountAsync(t => t.DueDate < now && t.Status != TaskItemStatus.Done, ct);

        var byPriority = await db.Tasks.AsNoTracking()
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int PriorityCount(TaskPriority priority) =>
            byPriority.FirstOrDefault(x => x.Priority == priority)?.Count ?? 0;

        return new TaskStats(
            byStatus.Sum(x => x.Count),
            Count(TaskItemStatus.Todo),
            Count(TaskItemStatus.InProgress),
            Count(TaskItemStatus.Done),
            overdue,
            new PriorityCounts(
                PriorityCount(TaskPriority.Low),
                PriorityCount(TaskPriority.Medium),
                PriorityCount(TaskPriority.High),
                PriorityCount(TaskPriority.Critical)));
    }

    private IQueryable<TaskItem> Filter(TaskQuery q)
    {
        var query = db.Tasks.AsNoTracking();

        if (q.Status is { } status)
        {
            query = query.Where(t => t.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            // LIKE is case-insensitive for ASCII in SQLite. % and _ typed by the client are escaped
            // so they are searched for literally instead of acting as wildcards.
            var pattern = $"%{EscapeLike(q.Search.Trim())}%";
            query = query.Where(t =>
                EF.Functions.Like(t.Title, pattern, "\\") ||
                (t.Description != null && EF.Functions.Like(t.Description, pattern, "\\")) ||
                (t.Assignee != null && EF.Functions.Like(t.Assignee, pattern, "\\")) ||
                t.Tags.Any(tag => EF.Functions.Like(tag, pattern, "\\")));
        }

        if (q.Priority is { } priority)
        {
            query = query.Where(t => t.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(q.Tag))
        {
            var tag = q.Tag.Trim().ToLowerInvariant(); // tags are stored in lower case
            query = query.Where(t => t.Tags.Contains(tag));
        }

        if (!string.IsNullOrWhiteSpace(q.Assignee))
        {
            // LIKE without wildcards: equality that ignores ASCII case.
            var assignee = EscapeLike(q.Assignee.Trim());
            query = query.Where(t => t.Assignee != null && EF.Functions.Like(t.Assignee, assignee, "\\"));
        }

        if (q.Overdue)
        {
            var now = DateTime.UtcNow;
            query = query.Where(t => t.DueDate < now && t.Status != TaskItemStatus.Done);
        }

        if (q.DueBefore is { } dueBefore)
        {
            query = query.Where(t => t.DueDate < dueBefore);
        }

        if (q.DueAfter is { } dueAfter)
        {
            query = query.Where(t => t.DueDate > dueAfter);
        }

        return query;
    }

    // Keeps only the tasks that come after the cursor in the order used by Sort below.
    private static IQueryable<TaskItem> After(IQueryable<TaskItem> query, TaskCursor? cursor)
    {
        if (cursor is null)
        {
            return query;
        }

        var id = cursor.Id;
        switch (cursor.Sort, cursor.Descending)
        {
            case (TaskSortField.CreatedAt, false):
                var createdAfter = cursor.DateValue;
                return query.Where(t => t.CreatedAt > createdAfter || (t.CreatedAt == createdAfter && t.Id > id));
            case (TaskSortField.CreatedAt, true):
                var createdBefore = cursor.DateValue;
                return query.Where(t => t.CreatedAt < createdBefore || (t.CreatedAt == createdBefore && t.Id > id));

            case (TaskSortField.UpdatedAt, false):
                var updatedAfter = cursor.DateValue;
                return query.Where(t => (t.UpdatedAt ?? t.CreatedAt) > updatedAfter
                    || ((t.UpdatedAt ?? t.CreatedAt) == updatedAfter && t.Id > id));
            case (TaskSortField.UpdatedAt, true):
                var updatedBefore = cursor.DateValue;
                return query.Where(t => (t.UpdatedAt ?? t.CreatedAt) < updatedBefore
                    || ((t.UpdatedAt ?? t.CreatedAt) == updatedBefore && t.Id > id));

            // Tasks without a due date are last in both directions.
            case (TaskSortField.DueDate, _) when cursor.Value is null:
                return query.Where(t => t.DueDate == null && t.Id > id);
            case (TaskSortField.DueDate, false):
                var dueAfter = cursor.DateValue;
                return query.Where(t => t.DueDate > dueAfter || (t.DueDate == dueAfter && t.Id > id) || t.DueDate == null);
            case (TaskSortField.DueDate, true):
                var dueBefore = cursor.DateValue;
                return query.Where(t => t.DueDate < dueBefore || (t.DueDate == dueBefore && t.Id > id) || t.DueDate == null);

            case (TaskSortField.Title, false):
                var titleAfter = cursor.Value!;
                return query.Where(t => string.Compare(t.Title, titleAfter) > 0 || (t.Title == titleAfter && t.Id > id));
            case (TaskSortField.Title, true):
                var titleBefore = cursor.Value!;
                return query.Where(t => string.Compare(t.Title, titleBefore) < 0 || (t.Title == titleBefore && t.Id > id));

            case (TaskSortField.Priority, false):
                var priorityAbove = cursor.PriorityValue;
                return query.Where(t => t.Priority > priorityAbove || (t.Priority == priorityAbove && t.Id > id));
            case (TaskSortField.Priority, true):
                var priorityBelow = cursor.PriorityValue;
                return query.Where(t => t.Priority < priorityBelow || (t.Priority == priorityBelow && t.Id > id));

            case (_, true):
                return query.Where(t => t.Id < id);
            default:
                return query.Where(t => t.Id > id);
        }
    }

    // Id is always the last sort key, so pages are stable when other values are equal.
    private static IQueryable<TaskItem> Sort(IQueryable<TaskItem> query, TaskQuery q) => (q.Sort, q.Descending) switch
    {
        (TaskSortField.CreatedAt, false) => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
        (TaskSortField.CreatedAt, true) => query.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Id),
        // A task that was never changed counts as updated when it was created.
        (TaskSortField.UpdatedAt, false) => query.OrderBy(t => t.UpdatedAt ?? t.CreatedAt).ThenBy(t => t.Id),
        (TaskSortField.UpdatedAt, true) => query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt).ThenBy(t => t.Id),
        (TaskSortField.Priority, false) => query.OrderBy(t => t.Priority).ThenBy(t => t.Id),
        (TaskSortField.Priority, true) => query.OrderByDescending(t => t.Priority).ThenBy(t => t.Id),
        (TaskSortField.DueDate, false) => query.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id),
        (TaskSortField.DueDate, true) => query.OrderBy(t => t.DueDate == null).ThenByDescending(t => t.DueDate).ThenBy(t => t.Id),
        (TaskSortField.Title, false) => query.OrderBy(t => t.Title).ThenBy(t => t.Id),
        (TaskSortField.Title, true) => query.OrderByDescending(t => t.Title).ThenBy(t => t.Id),
        (_, true) => query.OrderByDescending(t => t.Id),
        _ => query.OrderBy(t => t.Id)
    };

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    public async Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct) =>
        await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<TaskItem> AddAsync(TaskItem task, CancellationToken ct)
    {
        task.CreatedAt = DateTime.UtcNow;
        task.CompletedAt = task.Status == TaskItemStatus.Done ? task.CreatedAt : null;
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return task;
    }

    public async Task<TaskItem?> UpdateAsync(int id, Action<TaskItem> change, CancellationToken ct)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
        {
            return null;
        }

        var previousStatus = task.Status;
        change(task);
        Touch(task, previousStatus);
        await db.SaveChangesAsync(ct);
        return task;
    }

    // Sets the timestamps that follow from a change.
    private static void Touch(TaskItem task, TaskItemStatus previousStatus)
    {
        var now = DateTime.UtcNow;
        if (task.Status != TaskItemStatus.Done)
        {
            task.CompletedAt = null;
        }
        else if (previousStatus != TaskItemStatus.Done)
        {
            task.CompletedAt = now;
        }

        task.UpdatedAt = now;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct) =>
        await db.Tasks.Where(t => t.Id == id).ExecuteDeleteAsync(ct) > 0;
}
