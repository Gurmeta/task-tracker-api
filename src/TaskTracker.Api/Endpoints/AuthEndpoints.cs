using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;
using TaskTracker.Api.Security;
using TaskTracker.Api.Validation;

namespace TaskTracker.Api.Endpoints;

public static class AuthEndpoints
{
    private const long MaxRequestBodyBytes = 4 * 1024;

    // Verified when the email is unknown, so both cases take about the same time.
    private static readonly string DecoyHash = new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString());

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/auth")
            .WithTags("Accounts")
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodyBytes));

        group.MapPost("/register", async (
            RegisterRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenIssuer tokens,
            CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var user = new User
            {
                Email = NormalizeEmail(request.Email!),
                DisplayName = request.DisplayName!.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, request.Password!);

            if (await db.Users.AnyAsync(u => u.Email == user.Email, ct))
            {
                return EmailTaken();
            }

            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Another request registered the address in the meantime.
                return EmailTaken();
            }

            return Results.Created("/api/v1/auth/me", SignIn(user, tokens));
        })
            .RequireRateLimiting(RateLimitingExtensions.AuthPolicy)
            .WithSummary("Create an account and sign in")
            .WithDescription("The password needs 10 to 128 characters.")
            .Produces<AuthResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", async (
            LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenIssuer tokens,
            CancellationToken ct) =>
        {
            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var email = NormalizeEmail(request.Email!);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
            var result = hasher.VerifyHashedPassword(user ?? new User(), user?.PasswordHash ?? DecoyHash, request.Password!);
            if (user is null || result == PasswordVerificationResult.Failed)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Sign-in failed",
                    detail: "The email or the password is not correct.");
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = hasher.HashPassword(user, request.Password!);
                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(SignIn(user, tokens));
        })
            .RequireRateLimiting(RateLimitingExtensions.AuthPolicy)
            .WithSummary("Sign in")
            .WithDescription("Send the returned token as `Authorization: Bearer <token>`.")
            .Produces<AuthResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/me", async (CurrentUser current, AppDbContext db, CancellationToken ct) =>
        {
            var user = current.Id is null ? null : await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == current.Id, ct);
            return user is null ? SignInRequired() : Results.Ok(UserResponse.From(user));
        })
            .WithSummary("The signed-in user")
            .Produces<UserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", (CurrentUser current) => current.Id is null ? SignInRequired() : Results.NoContent())
            .WithSummary("Sign out")
            .WithDescription("Tokens are not stored on the server: the client discards its token, which expires within an hour.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return routes;
    }

    private static AuthResponse SignIn(User user, TokenIssuer tokens) =>
        new(tokens.Issue(user), "Bearer", (int)TokenIssuer.Lifetime.TotalSeconds, UserResponse.From(user));

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static IResult EmailTaken() => Results.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Email already registered",
        detail: "An account with this email exists. Sign in instead.");

    private static IResult SignInRequired() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized, title: "Sign-in required", detail: "Send a valid access token.");
}
