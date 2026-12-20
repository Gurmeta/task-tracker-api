using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Models;
using TaskTracker.Api.Services;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Endpoints;

public static class TaskEndpoints
{
    // Task requests are tiny (a title and a description). Anything bigger is rejected with 413.
    private const long MaxRequestBodyBytes = 64 * 1024;
    private const string MergePatch = "application/merge-patch+json";

    // Extension method: lets Program.cs call app.MapTaskEndpoints().
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder routes)
    {
        MapTasks(routes, "/api/v1/tasks");

        // The original address keeps working for existing clients. It is left out of the
        // OpenAPI document, so new clients only find the versioned one.
        MapTasks(routes, "/tasks").ExcludeFromDescription();

        routes.MapTaskEvents();

        return routes;
    }

    private static RouteGroupBuilder MapTasks(IEndpointRouteBuilder routes, string prefix)
    {
        var group = routes.MapGroup(prefix)
            .WithTags("Tasks")
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodyBytes));

        // GET /tasks?status=Done&search=docs&overdue=true&sort=dueDate&order=desc&limit=20&offset=40
        group.MapGet("/", async (
            [AsParameters] TaskListParameters parameters, HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            if (!parameters.TryBuildQuery(out var query, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            // The total lets a client know whether there are more pages to ask for.
            http.Response.Headers["X-Total-Count"] = (await store.CountAsync(query, ct)).ToString();

            // One extra row tells whether a next page exists without another query.
            var tasks = await store.GetAllAsync(query with { Limit = query.Limit + 1 }, ct);
            if (tasks.Count > query.Limit)
            {
                tasks = tasks.Take(query.Limit).ToList();
                http.Response.Headers["X-Next-Cursor"] = TaskCursor.After(tasks[^1], query).Encode();
            }

            return Results.Ok(tasks);
        })
            .WithSummary($"List tasks: filter, search, sort and page (up to {TaskListParameters.MaxLimit} per page)")
            .WithDescription(
                "All filters can be combined. Tasks without a due date always come last when sorting by dueDate. " +
                "The `X-Total-Count` response header has the total number of matching tasks. " +
                "If there are more tasks, send the `X-Next-Cursor` response header back as `cursor` to get the next page.")
            .Produces<IReadOnlyList<TaskItem>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/stats", async (ITaskStore store, CancellationToken ct) =>
            Results.Ok(await store.GetStatsAsync(ct)))
            .WithSummary("Task counts by status and priority, and the number of overdue tasks")
            .Produces<TaskStats>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", async (
            int id, bool? includeDeleted, HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            var task = await store.GetByIdAsync(id, ct, includeDeleted ?? false);
            return task is null ? TaskNotFound(id) : OkWithETag(http, task);
        })
            .WithSummary("Get one task")
            .WithDescription("The `ETag` response header has the version of the task, for use in `If-Match`.")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            CreateTaskRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            if (idempotencyKey is not null
                && (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > IdempotencyRecord.MaxKeyLength))
            {
                return ValidationError(
                    "Idempotency-Key", $"Idempotency-Key must have 1 to {IdempotencyRecord.MaxKeyLength} characters.");
            }

            var task = new TaskItem
            {
                Title = request.Title!.Trim(),
                Description = request.Description?.Trim(),
                DueDate = request.DueDate,
                Priority = request.Priority ?? TaskPriority.Medium,
                Tags = TagListAttribute.Normalize(request.Tags),
                Assignee = NullIfBlank(request.Assignee)
            };

            var result = idempotencyKey is null
                ? new CreateResult(CreateOutcome.Created, await store.AddAsync(task, ct))
                : await store.AddOnceAsync(task, idempotencyKey, Hash(request), ct);

            if (result.Outcome == CreateOutcome.KeyWasReused)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Idempotency-Key was already used",
                    detail: "This Idempotency-Key belongs to a request with a different body. Use a new key for a new task.");
            }

            if (result.Outcome == CreateOutcome.Replayed)
            {
                http.Response.Headers["X-Idempotency-Replayed"] = "true";
            }

            http.Response.Headers.ETag = IfMatch.ETag(result.Task!.Version);
            return Results.Created($"{prefix}/{result.Task.Id}", result.Task);
        })
            .WithSummary("Create a task")
            .WithDescription(
                "Send a unique `Idempotency-Key` to make retries safe: for 24 hours the same key and body return " +
                "the original response, marked with `X-Idempotency-Replayed: true`, instead of a second task.")
            .Produces<TaskItem>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:int}", async (
            int id, UpdateTaskRequest request, [FromHeader(Name = "If-Match")] string? ifMatch,
            HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var result = await store.UpdateAsync(id, task =>
            {
                task.Title = request.Title!.Trim();
                task.Description = request.Description?.Trim();
                task.Status = request.Status!.Value;
                task.DueDate = request.DueDate;
                task.Priority = request.Priority ?? TaskPriority.Medium;
                task.Tags = TagListAttribute.Normalize(request.Tags);
                task.Assignee = NullIfBlank(request.Assignee);
            }, IfMatch.Parse(ifMatch), ct);
            return ToResponse(http, id, result);
        })
            .WithSummary("Replace a task")
            .WithDescription(
                "Optional fields that are left out are reset. With `If-Match` the change is made only if the task " +
                "still has that version; otherwise the answer is `412`.")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapPatch("/{id:int}", async (
            int id, PatchTaskRequest request, [FromHeader(Name = "If-Match")] string? ifMatch,
            HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var title = request.Title?.Trim();
            if (title is { Length: 0 })
            {
                return ValidationError("title", "The title cannot be empty.");
            }

            var merge = http.Request.ContentType?.StartsWith(MergePatch, StringComparison.OrdinalIgnoreCase) == true;
            if (merge && request.HasTitle && request.Title is null)
            {
                return ValidationError("title", "The title cannot be removed.");
            }

            if (merge && ((request.HasStatus && request.Status is null) || (request.HasPriority && request.Priority is null)))
            {
                return ValidationError(
                    request.HasStatus && request.Status is null ? "status" : "priority", "This property cannot be removed.");
            }

            // With a merge patch a property that was sent counts even when it is null.
            var description = request.Description is not null || (merge && request.HasDescription);
            var dueDate = request.DueDate is not null || (merge && request.HasDueDate);
            var tags = request.Tags is not null || (merge && request.HasTags);
            var assignee = request.Assignee is not null || (merge && request.HasAssignee);

            if (title is null && request.Status is null && request.Priority is null
                && !description && !dueDate && !tags && !assignee)
            {
                return ValidationError(
                    "", "Send at least one of: title, description, status, dueDate, priority, tags, assignee.");
            }

            var result = await store.UpdateAsync(id, task =>
            {
                task.Title = title ?? task.Title;
                task.Status = request.Status ?? task.Status;
                task.Priority = request.Priority ?? task.Priority;
                if (description)
                {
                    task.Description = request.Description?.Trim();
                }

                if (dueDate)
                {
                    task.DueDate = request.DueDate;
                }

                if (tags)
                {
                    task.Tags = TagListAttribute.Normalize(request.Tags);
                }

                if (assignee)
                {
                    task.Assignee = NullIfBlank(request.Assignee);
                }
            }, IfMatch.Parse(ifMatch), ct);
            return ToResponse(http, id, result);
        })
            .WithSummary("Change only the properties that are sent")
            .WithDescription(
                "With `Content-Type: application/merge-patch+json` a `null` clears description, dueDate, tags or " +
                "assignee. Supports `If-Match` in the same way as `PUT`.")
            .Accepts<PatchTaskRequest>("application/json", MergePatch)
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapDelete("/{id:int}", async (
            int id, bool? permanent, [FromHeader(Name = "If-Match")] string? ifMatch,
            HttpContext http, ITaskStore store, CancellationToken ct) =>
        {
            var result = await store.DeleteAsync(id, permanent ?? false, IfMatch.Parse(ifMatch), ct);
            return result.Outcome == ChangeOutcome.Done ? Results.NoContent() : ToResponse(http, id, result);
        })
            .WithSummary("Delete a task")
            .WithDescription(
                "The task can be restored later. `permanent=true` removes it for good, together with its history; " +
                "that also works for a task that is already deleted.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapPost("/{id:int}/restore", async (
            int id, [FromHeader(Name = "If-Match")] string? ifMatch,
            HttpContext http, ITaskStore store, CancellationToken ct) =>
            ToResponse(http, id, await store.RestoreAsync(id, IfMatch.Parse(ifMatch), ct)))
            .WithSummary("Restore a deleted task")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapTaskHistory();
        group.MapBulkTasks();

        return group;
    }

    private static IResult OkWithETag(HttpContext http, TaskItem task)
    {
        http.Response.Headers.ETag = IfMatch.ETag(task.Version);
        return Results.Ok(task);
    }

    private static IResult ToResponse(HttpContext http, int id, ChangeResult result) => result.Outcome switch
    {
        ChangeOutcome.Done => OkWithETag(http, result.Task!),
        ChangeOutcome.VersionMismatch => Results.Problem(
            statusCode: StatusCodes.Status412PreconditionFailed,
            title: "Task was changed",
            detail: $"Task {id} now has the ETag {IfMatch.ETag(result.Task!.Version)}. Read it again before changing it."),
        ChangeOutcome.NotDeleted => Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Task is not deleted",
            detail: $"Task {id} is not deleted, so there is nothing to restore."),
        _ => TaskNotFound(id)
    };

    internal static IResult ValidationError(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static string Hash(CreateTaskRequest request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Same error format (RFC 9457 problem details) as the validation errors, so every
    // error response has a JSON body that says what went wrong.
    internal static IResult TaskNotFound(int id) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Task not found",
            detail: $"Task {id} was not found.");
}
