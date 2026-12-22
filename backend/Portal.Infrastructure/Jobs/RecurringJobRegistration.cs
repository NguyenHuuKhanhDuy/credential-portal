using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portal.Application.Options;

namespace Portal.Infrastructure.Jobs;

public static class RecurringJobRegistration
{
    /// <summary>Registers (or updates, or removes) the recurring jobs from configuration. Call once at startup.</summary>
    public static void RegisterRecurringJobs(this IServiceProvider services)
    {
        var manager = services.GetRequiredService<IRecurringJobManager>();
        // Not switched off with the other cleanup: deleting credential content is part of the promise made to partners.
        manager.AddOrUpdate<CredentialJobs>(
            CredentialJobs.JobId,
            job => job.RunAsync(CancellationToken.None),
            "*/5 * * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });

        var cleanup = services.GetRequiredService<IOptions<JobsOptions>>().Value.Cleanup;
        if (!cleanup.Enabled)
        {
            manager.RemoveIfExists(CleanupJobs.JobId);
            return;
        }

        manager.AddOrUpdate<CleanupJobs>(
            CleanupJobs.JobId,
            job => job.RunAsync(CancellationToken.None),
            cleanup.Cron,
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
    }
}
