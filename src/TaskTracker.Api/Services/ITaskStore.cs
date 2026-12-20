using TaskTracker.Api.Models;

namespace TaskTracker.Api.Services;

public enum ChangeOutcome
{
    Done,
    NotFound,
    VersionMismatch, // If-Match names another version
    NotDeleted       // restore of a task that is not deleted
}

public record ChangeResult(ChangeOutcome Outcome, TaskItem? Task = null);

public enum CreateOutcome
{
    Created,
    Replayed,     // the same request was already handled; Task is the original answer
    KeyWasReused  // the key belongs to a different request
}

public record CreateResult(CreateOutcome Outcome, TaskItem? Task = null);

// RejectedId is the first task that refused the change; nothing is saved in that case.
public record BulkChangeResult(IReadOnlyList<TaskItem> Tasks, IReadOnlyList<int> NotFoundIds, int? RejectedId = null);

public interface ITaskStore
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery query, CancellationToken ct);
    Task<int> CountAsync(TaskQuery query, CancellationToken ct);
    Task<TaskStats> GetStatsAsync(CancellationToken ct);
    Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct, bool includeDeleted = false);

    Task<TaskItem> AddAsync(TaskItem task, CancellationToken ct);
    Task<CreateResult> AddOnceAsync(TaskItem task, string idempotencyKey, string requestHash, CancellationToken ct);

    // Loads the task, lets the caller change it and saves it. The store itself looks after the
    // version, the timestamps and the history. "change" can run more than once if requests collide.
    Task<ChangeResult> UpdateAsync(int id, Action<TaskItem> change, IfMatch? ifMatch, CancellationToken ct);
    Task<ChangeResult> DeleteAsync(int id, bool permanent, IfMatch? ifMatch, CancellationToken ct);
    Task<ChangeResult> RestoreAsync(int id, IfMatch? ifMatch, CancellationToken ct);

    // All or nothing. "change" returns false to refuse a task, which cancels the whole operation.
    Task<BulkChangeResult> UpdateManyAsync(IReadOnlyCollection<int> ids, Func<TaskItem, bool> change, CancellationToken ct);
    Task<BulkChangeResult> DeleteManyAsync(IReadOnlyCollection<int> ids, bool permanent, CancellationToken ct);

    // Newest first. The history of a task is null if the task never existed.
    Task<IReadOnlyList<TaskEvent>?> GetHistoryAsync(int id, int limit, CancellationToken ct);
    Task<IReadOnlyList<TaskEvent>> GetEventsAsync(int limit, CancellationToken ct);
}
