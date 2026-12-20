using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Models;

public static class BulkLimits
{
    public const int MaxIds = 100;
}

public record BulkUpdateRequest
{
    [Required, Length(1, BulkLimits.MaxIds)]
    public List<int>? Ids { get; init; }

    public TaskItemStatus? Status { get; init; }

    public TaskPriority? Priority { get; init; }

    [TagList]
    public List<string>? AddTags { get; init; }
}

public record BulkDeleteRequest
{
    [Required, Length(1, BulkLimits.MaxIds)]
    public List<int>? Ids { get; init; }

    public bool Permanent { get; init; }
}

public record BulkUpdateResponse(int UpdatedCount, IReadOnlyList<TaskItem> Tasks, IReadOnlyList<int> NotFoundIds);

public record BulkDeleteResponse(int DeletedCount, bool Permanent, IReadOnlyList<int> NotFoundIds);
