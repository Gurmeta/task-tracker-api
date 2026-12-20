using Microsoft.Extensions.Diagnostics.HealthChecks;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Observability;

// Readiness: can this instance reach its database right now?
public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
        await db.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy()
            : new HealthCheckResult(context.Registration.FailureStatus, "The database is not reachable.");
}
