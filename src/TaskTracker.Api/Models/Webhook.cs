using System.Text.Json.Serialization;

namespace TaskTracker.Api.Models;

public static class WebhookEvents
{
    public const string Created = "task.created";
    public const string Updated = "task.updated";
    public const string Completed = "task.completed";
    public const string Deleted = "task.deleted";
    public const string Restored = "task.restored";
    public const string Test = "webhook.test";

    // The events a webhook can subscribe to.
    public static readonly IReadOnlyList<string> All = [Created, Updated, Completed, Deleted, Restored];
}

public class Webhook
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public List<string> Events { get; set; } = [];

    // Needed in clear text to sign each delivery. Never returned after creation.
    public string Secret { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

// One attempt to deliver an event. It does not keep the payload, so a permanently deleted
// task leaves no copy behind here.
public class WebhookDelivery
{
    public int Id { get; set; }
    public int WebhookId { get; set; }

    [JsonIgnore]
    public Webhook? Webhook { get; set; }

    public string Event { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // "delivered" or "failed"
    public int? StatusCode { get; set; }
    public string? Error { get; set; }
    public string Signature { get; set; } = string.Empty;
    public int DurationMs { get; set; }
    public DateTime Timestamp { get; set; }
}
