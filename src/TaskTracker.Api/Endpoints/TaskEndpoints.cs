using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Models;
using TaskTracker.Api.Services;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Endpoints;

public static class TaskEndpoints
{
    // Task requests are tiny (a title and a description). Anything bigger is rejected with 413.
    private const long MaxRequestBodyBytes = 64 * 1024;

    // Extension method: lets Program.cs call app.MapTaskEndpoints().
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder routes)
    {
        MapTasks(routes, "/api/v1/tasks");

        // The original address keeps working for existing clients. It is left out of the
        // OpenAPI document, so new clients only find the versioned one.
        MapTasks(routes, "/tasks").ExcludeFromDescription();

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

        group.MapGet("/{id:int}", async (int id, ITaskStore store, CancellationToken ct) =>
        {
            var task = await store.GetByIdAsync(id, ct);
            return task is null ? TaskNotFound(id) : Results.Ok(task);
        })
            .WithSummary("Get one task")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CreateTaskRequest request, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var created = await store.AddAsync(new TaskItem
            {
                Title = request.Title!.Trim(),
                Description = request.Description?.Trim(),
                DueDate = request.DueDate,
                Priority = request.Priority ?? TaskPriority.Medium,
                Tags = TagListAttribute.Normalize(request.Tags),
                Assignee = NullIfBlank(request.Assignee)
            }, ct);
            return Results.Created($"{prefix}/{created.Id}", created);
        })
            .WithSummary("Create a task")
            .Produces<TaskItem>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:int}", async (int id, UpdateTaskRequest request, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var updated = await store.UpdateAsync(id, task =>
            {
                task.Title = request.Title!.Trim();
                task.Description = request.Description?.Trim();
                task.Status = request.Status!.Value;
                task.DueDate = request.DueDate;
                task.Priority = request.Priority ?? TaskPriority.Medium;
                task.Tags = TagListAttribute.Normalize(request.Tags);
                task.Assignee = NullIfBlank(request.Assignee);
            }, ct);
            return updated is null ? TaskNotFound(id) : Results.Ok(updated);
        })
            .WithSummary("Replace a task")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:int}", async (int id, PatchTaskRequest request, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var title = request.Title?.Trim();
            if (title is { Length: 0 })
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["title"] = ["The title cannot be empty."]
                });
            }

            if (title is null && request.Description is null && request.Status is null && request.DueDate is null
                && request.Priority is null && request.Tags is null && request.Assignee is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [""] = ["Send at least one of: title, description, status, dueDate, priority, tags, assignee."]
                });
            }

            var patched = await store.UpdateAsync(id, task =>
            {
                task.Title = title ?? task.Title;
                task.Description = request.Description?.Trim() ?? task.Description;
                task.Status = request.Status ?? task.Status;
                task.DueDate = request.DueDate ?? task.DueDate;
                task.Priority = request.Priority ?? task.Priority;
                task.Tags = request.Tags is null ? task.Tags : TagListAttribute.Normalize(request.Tags);
                task.Assignee = request.Assignee is null ? task.Assignee : NullIfBlank(request.Assignee);
            }, ct);
            return patched is null ? TaskNotFound(id) : Results.Ok(patched);
        })
            .WithSummary("Change only the properties that are sent")
            .Produces<TaskItem>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:int}", async (int id, ITaskStore store, CancellationToken ct) =>
            await store.DeleteAsync(id, ct) ? Results.NoContent() : TaskNotFound(id))
            .WithSummary("Delete a task")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Same error format (RFC 9457 problem details) as the validation errors, so every
    // error response has a JSON body that says what went wrong.
    private static IResult TaskNotFound(int id) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Task not found",
            detail: $"Task {id} was not found.");
}
