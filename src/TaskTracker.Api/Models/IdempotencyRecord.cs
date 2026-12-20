namespace TaskTracker.Api.Models;

// Remembers the answer to a POST that had an Idempotency-Key, so a retry gets the same
// answer instead of creating a second task.
public class IdempotencyRecord
{
    public const int MaxKeyLength = 128;

    public string Key { get; set; } = string.Empty;

    // Each user has their own keys; empty for anonymous requests.
    public string OwnerId { get; set; } = string.Empty;

    // Tells a real retry from a different request that reuses the key by mistake.
    public string RequestHash { get; set; } = string.Empty;
    public int TaskId { get; set; }

    // The task as it was right after it was created, in JSON.
    public string Response { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
