using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Models;

public record RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string? Email { get; init; }

    [Required, StringLength(64)]
    public string? DisplayName { get; init; }

    // Length matters more than character rules. The upper bound limits the cost of hashing.
    [Required, StringLength(128, MinimumLength = 10)]
    public string? Password { get; init; }
}

public record LoginRequest
{
    [Required, StringLength(254)]
    public string? Email { get; init; }

    [Required, StringLength(128)]
    public string? Password { get; init; }
}

public record UserResponse(string Id, string Email, string DisplayName, string Role, DateTime CreatedAt)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role, user.CreatedAt);
}

public record AuthResponse(string Token, string TokenType, int ExpiresIn, UserResponse User);
