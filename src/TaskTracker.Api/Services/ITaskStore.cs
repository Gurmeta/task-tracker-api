using TaskTracker.Api.Models;

namespace TaskTracker.Api.Services;

public interface ITaskStore
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery query, CancellationToken ct);
    Task<int> CountAsync(TaskQuery query, CancellationToken ct);
    Task<TaskStats> GetStatsAsync(CancellationToken ct);
    Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct);
    Task<TaskItem> AddAsync(TaskItem task, CancellationToken ct);

    // Loads the task, lets the caller change it and saves it. Returns null if it does not exist.
    // The store itself looks after UpdatedAt and CompletedAt.
    Task<TaskItem?> UpdateAsync(int id, Action<TaskItem> change, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}
