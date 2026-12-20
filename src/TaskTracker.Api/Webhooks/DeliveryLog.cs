using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Webhooks;

public static class DeliveryLog
{
    public const int KeptPerWebhook = 50;

    // Saves the attempts and keeps only the newest ones of each webhook.
    public static async Task SaveDeliveriesAsync(
        this AppDbContext db, IReadOnlyCollection<WebhookDelivery> deliveries, CancellationToken ct)
    {
        db.WebhookDeliveries.AddRange(deliveries);
        await db.SaveChangesAsync(ct);

        foreach (var webhookId in deliveries.Select(d => d.WebhookId).Distinct())
        {
            var attempts = db.WebhookDeliveries.IgnoreQueryFilters().Where(d => d.WebhookId == webhookId);
            var newestToDrop = await attempts
                .OrderByDescending(d => d.Id).Skip(KeptPerWebhook).Select(d => d.Id).FirstOrDefaultAsync(ct);
            if (newestToDrop > 0)
            {
                await attempts.Where(d => d.Id <= newestToDrop).ExecuteDeleteAsync(ct);
            }
        }
    }
}
