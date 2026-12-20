using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;
using TaskTracker.Api.Observability;
using TaskTracker.Api.Security;
using TaskTracker.Api.Webhooks;

namespace TaskTracker.Api.Services;

public class EfTaskStore(
    AppDbContext db, CorrelationContext correlation, TaskMetrics metrics, CurrentUser user, WebhookQueue webhooks)
    : ITaskStore
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan IdempotencyLifetime = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions StoredJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // These follow from a change or from the action itself, so the history does not repeat them.
    private static readonly HashSet<string> NotInHistory =
    [
        nameof(TaskItem.Version), nameof(TaskItem.UpdatedAt), nameof(TaskItem.CompletedAt), nameof(TaskItem.DeletedAt)
    ];

    // Webhook events of the running transaction. They are sent only once it is committed.
    private readonly List<WebhookNotification> _pending = [];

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
                PriorityCount(TaskPriority.Critical)),
            await Tasks(includeDeleted: true).CountAsync(t => t.DeletedAt != null, ct));
    }

    private IQueryable<TaskItem> Filter(TaskQuery q)
    {
        var query = Tasks(q.IncludeDeleted).AsNoTracking();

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

    private IQueryable<TaskItem> Tasks(bool includeDeleted) =>
        includeDeleted ? db.Tasks.IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]) : db.Tasks;

    public async Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct, bool includeDeleted = false) =>
        await Tasks(includeDeleted).AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<TaskItem> AddAsync(TaskItem task, CancellationToken ct)
    {
        // The history entry needs the id that the first save generates. The transaction makes
        // sure there is never a task without its entry.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AddWithEventAsync(task, ct);
        await transaction.CommitAsync(ct);
        SendPending();

        metrics.RecordChange("created");
        return task;
    }

    public async Task<CreateResult> AddOnceAsync(
        TaskItem task, string idempotencyKey, string requestHash, CancellationToken ct)
    {
        // SQLite lets one writing transaction in at a time, so of two simultaneous requests
        // with the same key the second one waits here and then finds the record of the first.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var oldest = DateTime.UtcNow - IdempotencyLifetime;
        await db.IdempotencyRecords.Where(r => r.CreatedAt < oldest).ExecuteDeleteAsync(ct);

        var owner = user.Id ?? string.Empty;
        var existing = await db.IdempotencyRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.OwnerId == owner && r.Key == idempotencyKey, ct);
        if (existing is not null)
        {
            await transaction.CommitAsync(ct);
            return existing.RequestHash == requestHash
                ? new CreateResult(
                    CreateOutcome.Replayed, JsonSerializer.Deserialize<TaskItem>(existing.Response, StoredJson))
                : new CreateResult(CreateOutcome.KeyWasReused);
        }

        await AddWithEventAsync(task, ct);
        db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Key = idempotencyKey,
            OwnerId = owner,
            RequestHash = requestHash,
            TaskId = task.Id,
            Response = JsonSerializer.Serialize(task, StoredJson),
            CreatedAt = task.CreatedAt
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        SendPending();

        metrics.RecordChange("created");
        return new CreateResult(CreateOutcome.Created, task);
    }

    private async Task AddWithEventAsync(TaskItem task, CancellationToken ct)
    {
        task.OwnerId = user.Id;
        task.CreatedAt = DateTime.UtcNow;
        task.CompletedAt = task.Status == TaskItemStatus.Done ? task.CreatedAt : null;
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);

        AddEvent(task, TaskEventAction.Created, []);
        await db.SaveChangesAsync(ct);
    }

    public Task<ChangeResult> UpdateAsync(
        int id, Action<TaskItem> change, IfMatch? ifMatch, CancellationToken ct) =>
        ChangeOneAsync(id, includeDeleted: false, ifMatch, task =>
        {
            ApplyUpdate(task, change);
            return Task.FromResult(ChangeOutcome.Done);
        }, "updated", ct);

    public Task<ChangeResult> DeleteAsync(int id, bool permanent, IfMatch? ifMatch, CancellationToken ct) =>
        // A task that is already soft-deleted can still be removed for good.
        ChangeOneAsync(id, includeDeleted: permanent, ifMatch, async task =>
        {
            await ApplyDeleteAsync(task, permanent, ct);
            return ChangeOutcome.Done;
        }, permanent ? "purged" : "deleted", ct);

    public Task<ChangeResult> RestoreAsync(int id, IfMatch? ifMatch, CancellationToken ct) =>
        ChangeOneAsync(id, includeDeleted: true, ifMatch, task =>
        {
            if (task.DeletedAt is null)
            {
                return Task.FromResult(ChangeOutcome.NotDeleted);
            }

            task.DeletedAt = null;
            task.UpdatedAt = DateTime.UtcNow;
            task.Version++;
            AddEvent(task, TaskEventAction.Restored, []);
            return Task.FromResult(ChangeOutcome.Done);
        }, "restored", ct);

    public async Task<BulkChangeResult> UpdateManyAsync(
        IReadOnlyCollection<int> ids, Func<TaskItem, bool> change, CancellationToken ct)
    {
        var result = await InTransactionAsync(async () =>
        {
            var tasks = await LoadManyAsync(ids, includeDeleted: false, ct);
            foreach (var task in tasks)
            {
                var accepted = true;
                ApplyUpdate(task, t => accepted = change(t));
                if (!accepted)
                {
                    db.ChangeTracker.Clear(); // drops the changes made so far
                    _pending.Clear();
                    return new BulkChangeResult([], [], task.Id);
                }
            }

            return new BulkChangeResult(tasks, NotFound(ids, tasks));
        }, ct);

        metrics.RecordChange("updated", result.Tasks.Count);
        return result;
    }

    public async Task<BulkChangeResult> DeleteManyAsync(
        IReadOnlyCollection<int> ids, bool permanent, CancellationToken ct)
    {
        var result = await InTransactionAsync(async () =>
        {
            var tasks = await LoadManyAsync(ids, includeDeleted: permanent, ct);
            foreach (var task in tasks)
            {
                await ApplyDeleteAsync(task, permanent, ct);
            }

            return new BulkChangeResult(tasks, NotFound(ids, tasks));
        }, ct);

        metrics.RecordChange(permanent ? "purged" : "deleted", result.Tasks.Count);
        return result;
    }

    private Task<List<TaskItem>> LoadManyAsync(IReadOnlyCollection<int> ids, bool includeDeleted, CancellationToken ct) =>
        Tasks(includeDeleted).Where(t => ids.Contains(t.Id)).OrderBy(t => t.Id).ToListAsync(ct);

    private static List<int> NotFound(IEnumerable<int> ids, IEnumerable<TaskItem> found) =>
        ids.Except(found.Select(t => t.Id)).ToList();

    private async Task<ChangeResult> ChangeOneAsync(
        int id, bool includeDeleted, IfMatch? ifMatch, Func<TaskItem, Task<ChangeOutcome>> change,
        string metricName, CancellationToken ct)
    {
        var result = await InTransactionAsync(async () =>
        {
            var task = await Tasks(includeDeleted).FirstOrDefaultAsync(t => t.Id == id, ct);
            if (task is null)
            {
                return new ChangeResult(ChangeOutcome.NotFound);
            }

            return ifMatch is not null && !ifMatch.Allows(task.Version)
                ? new ChangeResult(ChangeOutcome.VersionMismatch, task)
                : new ChangeResult(await change(task), task);
        }, ct);

        if (result.Outcome == ChangeOutcome.Done)
        {
            metrics.RecordChange(metricName);
        }

        return result;
    }

    // Runs the work and saves it in one transaction. If another request changed the same row first,
    // it starts over with fresh data, which also checks If-Match again.
    private async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            _pending.Clear();
            try
            {
                var result = await work();
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                SendPending();
                return result;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private void ApplyUpdate(TaskItem task, Action<TaskItem> change)
    {
        var previousStatus = task.Status;
        change(task);

        // EF Core remembers the values it loaded, so it can tell what is different now.
        var changes = db.Entry(task).Properties
            .Where(p => p.IsModified && !NotInHistory.Contains(p.Metadata.Name))
            .Select(p => new FieldChange
            {
                Field = JsonNamingPolicy.CamelCase.ConvertName(p.Metadata.Name),
                From = FormatValue(p.OriginalValue),
                To = FormatValue(p.CurrentValue)
            })
            .ToList();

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
        task.Version++;
        AddEvent(task, TaskEventAction.Updated, changes);
    }

    private async Task ApplyDeleteAsync(TaskItem task, bool permanent, CancellationToken ct)
    {
        if (permanent)
        {
            // "For good" includes the copies of the task in its history and in stored responses.
            await db.TaskEvents.Where(e => e.TaskId == task.Id).ExecuteDeleteAsync(ct);
            await db.IdempotencyRecords.Where(r => r.TaskId == task.Id).ExecuteDeleteAsync(ct);
            db.Tasks.Remove(task);
            AddEvent(task, TaskEventAction.Purged, []);
            return;
        }

        task.DeletedAt = DateTime.UtcNow;
        task.UpdatedAt = task.DeletedAt;
        task.Version++;
        AddEvent(task, TaskEventAction.Deleted, []);
    }

    private void SendPending()
    {
        _pending.ForEach(webhooks.Publish);
        _pending.Clear();
    }

    private static string WebhookEvent(TaskEventAction action, List<FieldChange> changes) => action switch
    {
        TaskEventAction.Created => WebhookEvents.Created,
        TaskEventAction.Restored => WebhookEvents.Restored,
        TaskEventAction.Deleted or TaskEventAction.Purged => WebhookEvents.Deleted,
        _ when changes.Any(c => c.Field == "status" && c.To == nameof(TaskItemStatus.Done)) => WebhookEvents.Completed,
        _ => WebhookEvents.Updated
    };

    // Every change of a task passes here, for the history and for the webhooks.
    private void AddEvent(TaskItem task, TaskEventAction action, List<FieldChange> changes)
    {
        _pending.Add(new WebhookNotification(WebhookEvent(action, changes), task));
        db.TaskEvents.Add(new TaskEvent
        {
            TaskId = task.Id,
            TaskTitle = action == TaskEventAction.Purged ? null : task.Title,
            Action = action,
            Changes = changes,
            Timestamp = DateTime.UtcNow,
            CorrelationId = correlation.Id,
            ActorName = user.DisplayName,
            OwnerId = task.OwnerId
        });
    }

    private static string? FormatValue(object? value) => value switch
    {
        null => null,
        DateTime date => date.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFFZ", CultureInfo.InvariantCulture),
        IEnumerable<string> list => string.Join(", ", list),
        _ => value.ToString()
    };

    public async Task<IReadOnlyList<TaskEvent>?> GetHistoryAsync(int id, int limit, CancellationToken ct)
    {
        var events = await db.TaskEvents.AsNoTracking()
            .Where(e => e.TaskId == id).OrderByDescending(e => e.Id).Take(limit).ToListAsync(ct);

        // Tasks from before version 1.3.0 have no entries until they change.
        return events.Count > 0 || await Tasks(includeDeleted: true).AnyAsync(t => t.Id == id, ct) ? events : null;
    }

    public async Task<IReadOnlyList<TaskEvent>> GetEventsAsync(int limit, CancellationToken ct) =>
        await db.TaskEvents.AsNoTracking().OrderByDescending(e => e.Id).Take(limit).ToListAsync(ct);
}
