using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;

namespace TaskTracker.Api.Observability;

public static class ObservabilityExtensions
{
    private const string ReadyTag = "ready";

    public static IServiceCollection AddObservability(this IServiceCollection services)
    {
        services.AddScoped<CorrelationContext>();
        services.AddSingleton<RequestStatistics>();
        services.AddSingleton<TaskMetrics>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [ReadyTag]);
        services.AddOpenTelemetry().WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddRuntimeInstrumentation()
            .AddMeter(TaskMetrics.MeterName)
            .AddPrometheusExporter());
        return services;
    }

    public static IEndpointRouteBuilder MapObservability(this IEndpointRouteBuilder routes)
    {
        // Liveness runs no checks: a process that answers is alive. If it also depended on the
        // database, an orchestrator would restart healthy instances during a database problem.
        var live = new HealthCheckOptions { Predicate = _ => false };
        routes.MapHealthChecks("/health", live).DisableRateLimiting();
        routes.MapHealthChecks("/health/live", live).DisableRateLimiting();

        // Readiness answers 503 while the database is not reachable, so no traffic is sent here.
        routes.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains(ReadyTag) })
            .DisableRateLimiting();

        routes.MapPrometheusScrapingEndpoint("/metrics").DisableRateLimiting();

        // The same traffic in a small JSON form, for the Metrics view of the web console.
        routes.MapGet("/api/v1/metrics/summary", (RequestStatistics statistics) => statistics.Summarize())
            .WithTags("Meta")
            .WithSummary("Recent request statistics of this instance");
        return routes;
    }
}
