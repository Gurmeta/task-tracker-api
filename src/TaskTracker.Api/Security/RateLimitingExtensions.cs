using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace TaskTracker.Api.Security;

public static class RateLimitingExtensions
{
    // One sliding window per client address. RateLimiting:PermitLimit = 0 turns the limit off.
    public static IServiceCollection AddClientRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:PermitLimit", 300);
        var window = TimeSpan.FromSeconds(configuration.GetValue("RateLimiting:WindowSeconds", 60));
        if (permitLimit < 0 || window <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                "RateLimiting:PermitLimit must be 0 or greater and RateLimiting:WindowSeconds must be positive.");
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

            options.OnRejected = async (context, _) =>
            {
                // After one full window the client certainly has permits again.
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var value) ? value : window;
                var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
                context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);

                await Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: "Too many requests",
                    detail: $"The limit is {permitLimit} requests per {window.TotalSeconds:0} seconds. Try again in {seconds} seconds.")
                    .ExecuteAsync(context.HttpContext);
            };
        });
    }
}
