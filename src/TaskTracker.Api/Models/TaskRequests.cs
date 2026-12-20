using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Models;

// What a client may send. Server-managed properties such as id and createdAt are not part of it.
// In POST and PUT an omitted priority means Medium and omitted tags mean none.
public record CreateTaskRequest
{
    [Required, StringLength(100)]
    public string? Title { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    public DateTime? DueDate { get; init; }

    public TaskPriority? Priority { get; init; }

    [TagList]
    public List<string>? Tags { get; init; }

    [StringLength(64)]
    public string? Assignee { get; init; }
}

public record UpdateTaskRequest
{
    [Required, StringLength(100)]
    public string? Title { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    // Nullable + Required: a missing status is an error instead of silently becoming Todo.
    [Required]
    public TaskItemStatus? Status { get; init; }

    public DateTime? DueDate { get; init; }

    public TaskPriority? Priority { get; init; }

    [TagList]
    public List<string>? Tags { get; init; }

    [StringLength(64)]
    public string? Assignee { get; init; }
}

// Partial update: only the properties present in the JSON body are changed. With
// Content-Type application/merge-patch+json (RFC 7386) an explicit null clears a property;
// with application/json a null is the same as leaving the property out.
public record PatchTaskRequest
{
    [StringLength(100, MinimumLength = 1)]
    public string? Title
    {
        get;
        init { field = value; HasTitle = true; }
    }

    [JsonIgnore] public bool HasTitle { get; private init; }

    [StringLength(500)]
    public string? Description
    {
        get;
        init { field = value; HasDescription = true; }
    }

    public TaskItemStatus? Status
    {
        get;
        init { field = value; HasStatus = true; }
    }

    public DateTime? DueDate
    {
        get;
        init { field = value; HasDueDate = true; }
    }

    public TaskPriority? Priority
    {
        get;
        init { field = value; HasPriority = true; }
    }

    [TagList]
    public List<string>? Tags
    {
        get;
        init { field = value; HasTags = true; }
    }

    [StringLength(64)]
    public string? Assignee
    {
        get;
        init { field = value; HasAssignee = true; }
    }

    // True when the property was in the body, even as null.
    [JsonIgnore] public bool HasDescription { get; private init; }
    [JsonIgnore] public bool HasStatus { get; private init; }
    [JsonIgnore] public bool HasDueDate { get; private init; }
    [JsonIgnore] public bool HasPriority { get; private init; }
    [JsonIgnore] public bool HasTags { get; private init; }
    [JsonIgnore] public bool HasAssignee { get; private init; }
}
