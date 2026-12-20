namespace TaskTracker.Api.Security;

// Who is making the current request. Scoped; empty for anonymous requests.
public sealed class CurrentUser
{
    public string? Id { get; set; }
    public string? DisplayName { get; set; }
}
