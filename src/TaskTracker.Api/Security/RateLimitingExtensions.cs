using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace TaskTracker.Api.Security;

public static class RateLimitingExtensions
{
    public const string AuthPolicy = "auth";
    public const string WebhookTestPolicy = "webhook-test";

    // One sliding window per client address. RateLimiting:PermitLimit = 0 turns the limit off.
    // Sign-in, registration and webhook tests have a second, lower limit (RateLimiting:AuthPermitLimit).
    public static IServiceCollection AddClientRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:PermitLimit", 300);
        var window = TimeSpan.FromSeconds(configuration.GetValue("RateLimiting:WindowSeconds", 60));
        var authPermitLimit = configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
        if (permitLimit < 0 || authPermitLimit < 0 || window <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                "RateLimiting limits must be 0 or greater and RateLimiting:WindowSeconds must be positive.");
        }

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                permitLimit == 0
                    ? RateLimitPartition.GetNoLimiter("off")
                    : RateLimitPartition.GetSlidingWindowLimiter(
                        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = window,
                            SegmentsPerWindow = 6,
                            QueueLimit = 0
                        }));

            // Each policy counts on its own: guessing passwords, and making the server call out.
            foreach (var policy in new[] { AuthPolicy, WebhookTestPolicy })
            {
                options.AddPolicy(policy, http =>
                    authPermitLimit == 0
                        ? RateLimitPartition.GetNoLimiter("off")
                        : RateLimitPartition.GetSlidingWindowLimiter(
                            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                            _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = authPermitLimit,
                                Window = window,
                                SegmentsPerWindow = 6,
                                QueueLimit = 0
                            }));
            }

            options.OnRejected = async (context, _) =>
            {
                // After one full window the client certainly has permits again.
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var value) ? value : window;
                var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
                context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);

                await Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: "Too many requests",
                    detail: $"The request limit was reached. Try again in {seconds} seconds.")
                    .ExecuteAsync(context.HttpContext);
            };
        });
    }
}
