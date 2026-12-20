using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;
using TaskTracker.Api.Security;
using TaskTracker.Api.Validation;
using TaskTracker.Api.Webhooks;

namespace TaskTracker.Api.Endpoints;

public static class WebhookEndpoints
{
    public const int MaxPerUser = 10;
    private const int DefaultDeliveries = 25;
    private const int MaxDeliveries = 100;

    public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/webhooks")
            .WithTags("Webhooks")
            .WithMetadata(new RequestSizeLimitAttribute(8 * 1024));

        // Without a sign-in both lists are empty: the query filters only show one's own webhooks.
        group.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok((await db.Webhooks.AsNoTracking().OrderBy(w => w.Id).ToListAsync(ct)).Select(WebhookResponse.From)))
            .WithSummary("Your webhooks")
            .Produces<IReadOnlyList<WebhookResponse>>(StatusCodes.Status200OK);

        group.MapGet("/deliveries", async (int? limit, AppDbContext db, CancellationToken ct) =>
        {
            if (limit is < 1 or > MaxDeliveries)
            {
                return TaskEndpoints.ValidationError("limit", $"limit must be between 1 and {MaxDeliveries}.");
            }

            var deliveries = await db.WebhookDeliveries.AsNoTracking().Include(d => d.Webhook)
                .OrderByDescending(d => d.Id).Take(limit ?? DefaultDeliveries).ToListAsync(ct);
            return Results.Ok(deliveries.Select(d => DeliveryResponse.From(d, d.Webhook!)));
        })
            .WithSummary("Latest delivery attempts of your webhooks, newest first")
            .Produces<IReadOnlyList<DeliveryResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("/", async (CreateWebhookRequest request, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            if (user.Id is null)
            {
                return SignInRequired();
            }

            if (!RequestValidator.TryValidate(request, out var errors))
            {
                return Results.ValidationProblem(errors);
            }

            var events = request.Events!.Distinct().ToList();
            if (events.Count == 0 || events.Except(WebhookEvents.All).Any())
            {
                return TaskEndpoints.ValidationError("events", $"Choose one or more of: {string.Join(", ", WebhookEvents.All)}.");
            }

            if (!IsAllowedUrl(request.Url!))
            {
                return TaskEndpoints.ValidationError(
                    "url", "Use an http or https address of a public host, without user name or password.");
            }

            if (await db.Webhooks.CountAsync(ct) >= MaxPerUser)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Too many webhooks",
                    detail: $"An account can have {MaxPerUser} webhooks. Delete one first.");
            }

            var hook = new Webhook
            {
                OwnerId = user.Id,
                Name = request.Name!.Trim(),
                Url = request.Url!,
                Events = events,
                Secret = request.Secret ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)),
                CreatedAt = DateTime.UtcNow
            };
            db.Webhooks.Add(hook);
            await db.SaveChangesAsync(ct);

            var shown = WebhookResponse.From(hook);
            return Results.Created($"/api/v1/webhooks/{hook.Id}", new CreatedWebhookResponse(
                shown.Id, shown.Name, shown.Url, shown.Events, shown.Active, shown.OwnerId, shown.CreatedAt,
                shown.SecretHint, hook.Secret));
        })
            .WithSummary("Add a webhook (needs sign-in)")
            .WithDescription(
                "Events are sent for your private tasks and for public tasks. Each request carries " +
                $"`{WebhookSender.SignatureHeader}: sha256=<HMAC of the body>`. The secret is only returned here.")
            .Produces<CreatedWebhookResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/test", async (
            int id, AppDbContext db, CurrentUser user, WebhookSender sender, CancellationToken ct) =>
        {
            if (user.Id is null)
            {
                return SignInRequired();
            }

            var hook = await db.Webhooks.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);
            if (hook is null)
            {
                return NotFound(id);
            }

            var delivery = await sender.SendAsync(hook, WebhookEvents.Test, null, ct);
            await db.SaveDeliveriesAsync([delivery], ct);
            return Results.Ok(DeliveryResponse.From(delivery, hook));
        })
            .RequireRateLimiting(RateLimitingExtensions.WebhookTestPolicy)
            .WithSummary("Send a test event now and return the result")
            .Produces<DeliveryResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:int}", async (int id, AppDbContext db, CurrentUser user, CancellationToken ct) =>
        {
            if (user.Id is null)
            {
                return SignInRequired();
            }

            // The delivery log goes with it (cascade).
            return await db.Webhooks.Where(w => w.Id == id).ExecuteDeleteAsync(ct) == 0 ? NotFound(id) : Results.NoContent();
        })
            .WithSummary("Delete a webhook")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    // An early, friendly check. The real protection is in PublicNetwork, when connecting.
    private static bool IsAllowedUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.UserInfo.Length == 0
        && !uri.IsLoopback
        && (!IPAddress.TryParse(uri.DnsSafeHost, out var address) || PublicNetwork.IsPublic(address));

    private static IResult SignInRequired() => Results.Problem(
        statusCode: StatusCodes.Status401Unauthorized, title: "Sign-in required", detail: "Sign in to manage webhooks.");

    private static IResult NotFound(int id) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound, title: "Webhook not found", detail: $"Webhook {id} was not found.");
}
