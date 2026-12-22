using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Jobs;

/// <summary>
/// Daily housekeeping: removes audit entries, refresh tokens and notifications older than the configured number of days.
/// Rows are removed in batches with a direct DELETE, so the cleanup itself does not go through the audit interceptor.
/// </summary>
public class CleanupJobs(AppDbContext db, IAuditWriter audit, IOptions<JobsOptions> options, ILogger<CleanupJobs> logger, TimeProvider time)
{
    public const string JobId = "cleanup-old-data";

    [DisableConcurrentExecution(timeoutInSeconds: 600)]
    [AutomaticRetry(Attempts = 2, DelaysInSeconds = [300, 1800])]
    public async Task RunAsync(CancellationToken ct = default)
    {
        var settings = options.Value.Cleanup;
        var now = time.GetUtcNow().UtcDateTime;
        var batch = settings.BatchSize > 0 ? settings.BatchSize : 5000;

        var auditRemoved = 0;
        if (settings.AuditLogRetentionDays > 0)
        {
            var cutoff = now.AddDays(-settings.AuditLogRetentionDays);
            auditRemoved = await DeleteInBatchesAsync(
                () => db.AuditLogs.Where(a => a.At < cutoff).OrderBy(a => a.At).Take(batch).ExecuteDeleteAsync(ct),
                ct);
        }

        var tokensRemoved = 0;
        if (settings.RefreshTokenRetentionDays > 0)
        {
            var cutoff = now.AddDays(-settings.RefreshTokenRetentionDays);
            tokensRemoved = await DeleteInBatchesAsync(
                () => db.RefreshTokens
                    .Where(t => t.ExpiresAt < cutoff || (t.RevokedAt != null && t.RevokedAt < cutoff))
                    .OrderBy(t => t.ExpiresAt)
                    .Take(batch)
                    .ExecuteDeleteAsync(ct),
                ct);
        }

        var notificationsRemoved = 0;
        if (settings.NotificationRetentionDays > 0)
        {
            var cutoff = now.AddDays(-settings.NotificationRetentionDays);
            notificationsRemoved = await DeleteInBatchesAsync(
                () => db.Notifications.Where(n => n.CreatedAt < cutoff).OrderBy(n => n.CreatedAt).Take(batch).ExecuteDeleteAsync(ct),
                ct);
        }

        await db.ExportFiles.Where(f => f.ExpiresAt < now).ExecuteDeleteAsync(ct);

        logger.LogInformation("Cleanup finished: {AuditRemoved} audit entries and {TokensRemoved} refresh tokens and {NotificationsRemoved} notifications removed", auditRemoved, tokensRemoved, notificationsRemoved);
        if (auditRemoved > 0 || tokensRemoved > 0 || notificationsRemoved > 0)
        {
            await audit.WriteAsync(
                AuditAction.Delete,
                "Cleanup",
                null,
                $"Scheduled cleanup removed {auditRemoved} audit entries, {tokensRemoved} refresh tokens and {notificationsRemoved} notifications",
                new { auditRemoved, tokensRemoved, notificationsRemoved, settings.AuditLogRetentionDays, settings.RefreshTokenRetentionDays, settings.NotificationRetentionDays },
                actorName: "system",
                ct: ct);
        }
    }

    private static async Task<int> DeleteInBatchesAsync(Func<Task<int>> deleteBatch, CancellationToken ct)
    {
        var total = 0;
        while (!ct.IsCancellationRequested)
        {
            var removed = await deleteBatch();
            total += removed;
            if (removed == 0)
            {
                break;
            }
        }

        return total;
    }
}
