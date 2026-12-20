using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Models;
using TaskTracker.Api.Services;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Endpoints;

public static class TaskBulkEndpoints
{
    public static void MapBulkTasks(this RouteGroupBuilder group)
    {
        group.MapPatch("/bulk", async (BulkUpdateRequest request, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var addTags = TagListAttribute.Normalize(request.AddTags);
            if (request.Status is null && request.Priority is null && addTags.Count == 0)
            {
                return TaskEndpoints.ValidationError("", "Send at least one of: status, priority, addTags.");
            }

            var result = await store.UpdateManyAsync(request.Ids!.Distinct().ToList(), task =>
            {
                task.Status = request.Status ?? task.Status;
                task.Priority = request.Priority ?? task.Priority;
                task.Tags = task.Tags.Union(addTags).ToList();
                return task.Tags.Count <= TagListAttribute.MaxCount;
            }, ct);

            return result.RejectedId is { } id
                ? TaskEndpoints.ValidationError(
                    "addTags", $"Task {id} would have more than {TagListAttribute.MaxCount} tags. Nothing was changed.")
                : Results.Ok(new BulkUpdateResponse(result.Tasks.Count, result.Tasks, result.NotFoundIds));
        })
            .WithSummary($"Set the status or priority of up to {BulkLimits.MaxIds} tasks, or add tags to them")
            .WithDescription("All changes are saved together or not at all. Unknown ids are listed in `notFoundIds`.")
            .Produces<BulkUpdateResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        // A body on DELETE has to be requested explicitly.
        group.MapDelete("/bulk", async ([FromBody] BulkDeleteRequest request, ITaskStore store, CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var result = await store.DeleteManyAsync(request.Ids!.Distinct().ToList(), request.Permanent, ct);
            return Results.Ok(new BulkDeleteResponse(result.Tasks.Count, request.Permanent, result.NotFoundIds));
        })
            .WithSummary($"Delete up to {BulkLimits.MaxIds} tasks")
            .WithDescription("Works like `DELETE` on a single task, including `permanent`, for all of them together.")
            .Produces<BulkDeleteResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();
    }
}
