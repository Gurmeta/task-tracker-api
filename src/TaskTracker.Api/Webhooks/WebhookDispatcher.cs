using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Webhooks;

// Takes task changes from the queue and delivers them to the webhooks that may see the task.
public sealed class WebhookDispatcher(
    WebhookQueue queue, WebhookSender sender, IServiceScopeFactory scopes, ILogger<WebhookDispatcher> logger)
    : BackgroundService
{
    private const int Parallelism = 8;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notification in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await DispatchAsync(notification, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One failure must not stop the service.
                logger.LogError(ex, "Could not deliver {Event} of task {TaskId}.", notification.Event, notification.Task.Id);
            }
        }
    }

    private async Task DispatchAsync(WebhookNotification notification, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // There is no signed-in user here, so the owner filter is replaced by this rule:
        // a private task goes only to its owner's webhooks, a public task to everyone's.
        var owner = notification.Task.OwnerId;
        var hooks = await db.Webhooks.IgnoreQueryFilters().AsNoTracking()
            .Where(w => w.Active && (owner == null || w.OwnerId == owner) && w.Events.Contains(notification.Event))
            .ToListAsync(ct);

        foreach (var batch in hooks.Chunk(Parallelism))
        {
            var deliveries = await Task.WhenAll(
                batch.Select(hook => sender.SendAsync(hook, notification.Event, notification.Task, ct)));
            await db.SaveDeliveriesAsync(deliveries, ct);
        }
    }
}
