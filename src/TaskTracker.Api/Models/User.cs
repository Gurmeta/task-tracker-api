namespace TaskTracker.Api.Models;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    // Stored in lower case, so one address cannot be registered twice with different casing.
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; }
}
