using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Portal.Infrastructure.Persistence;

/// <summary>Nothing works without the database, so an outage reports Unhealthy.</summary>
public class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        if (await db.Database.CanConnectAsync(timeout.Token))
        {
            return HealthCheckResult.Healthy();
        }

        return HealthCheckResult.Unhealthy("The database cannot be reached.");
    }
}
