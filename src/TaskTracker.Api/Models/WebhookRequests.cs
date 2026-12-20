using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Models;

public record CreateWebhookRequest
{
    [Required, StringLength(64)]
    public string? Name { get; init; }

    [Required, StringLength(2048)]
    public string? Url { get; init; }

    [Required]
    public List<string>? Events { get; init; }

    // Generated when left out.
    [StringLength(128, MinimumLength = 16)]
    public string? Secret { get; init; }
}

public record WebhookResponse(
    int Id, string Name, string Url, IReadOnlyList<string> Events, bool Active, string OwnerId,
    DateTime CreatedAt, string SecretHint)
{
    public static WebhookResponse From(Webhook hook) => new(
        hook.Id, hook.Name, hook.Url, hook.Events, hook.Active, hook.OwnerId, hook.CreatedAt, "…" + hook.Secret[^4..]);
}

// The only answer that contains the secret.
public record CreatedWebhookResponse(
    int Id, string Name, string Url, IReadOnlyList<string> Events, bool Active, string OwnerId,
    DateTime CreatedAt, string SecretHint, string Secret);

public record DeliveryResponse(
    int Id, int WebhookId, string WebhookName, string Url, string Event, string Status, int? StatusCode,
    string? Error, string Signature, int DurationMs, DateTime Timestamp)
{
    public static DeliveryResponse From(WebhookDelivery d, Webhook hook) => new(
        d.Id, d.WebhookId, hook.Name, hook.Url, d.Event, d.Status, d.StatusCode, d.Error, d.Signature,
        d.DurationMs, d.Timestamp);
}
