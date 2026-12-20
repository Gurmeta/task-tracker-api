using TaskTracker.Api.Models;
using TaskTracker.Api.Services;

namespace TaskTracker.Api.Endpoints;

public static class TaskEventEndpoints
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 100;

    public static void MapTaskHistory(this RouteGroupBuilder group) =>
        group.MapGet("/{id:int}/history", async (int id, int? limit, ITaskStore store, CancellationToken ct) =>
        {
            if (limit is < 1 or > MaxLimit)
            {
                return InvalidLimit();
            }

            var events = await store.GetHistoryAsync(id, limit ?? DefaultLimit, ct);
            return events is null ? TaskEndpoints.TaskNotFound(id) : Results.Ok(events);
        })
            .WithSummary("History of one task, newest first")
            .WithDescription($"Returns up to `limit` entries (default {DefaultLimit}, maximum {MaxLimit}). Also works for deleted tasks.")
            .Produces<IReadOnlyList<TaskEvent>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

    public static void MapTaskEvents(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/v1/events", async (int? limit, ITaskStore store, CancellationToken ct) =>
            limit is < 1 or > MaxLimit
                ? InvalidLimit()
                : Results.Ok(await store.GetEventsAsync(limit ?? DefaultLimit, ct)))
            .WithTags("Events")
            .WithSummary("Latest changes of all tasks, newest first")
            .WithDescription($"Returns up to `limit` entries (default {DefaultLimit}, maximum {MaxLimit}).")
            .Produces<IReadOnlyList<TaskEvent>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

    private static IResult InvalidLimit() =>
        TaskEndpoints.ValidationError("limit", $"limit must be between 1 and {MaxLimit}.");
}
