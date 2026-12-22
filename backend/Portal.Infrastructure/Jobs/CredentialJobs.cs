using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Features.Credentials.Services;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Jobs;

/// <summary>
/// Deletes what must not stay: the content of share links that are expired, revoked or used up, received data past its
/// date, and old sessions and codes. Every check also happens on request, so this only removes what is left behind.
/// </summary>
public class CredentialJobs(AppDbContext db, CredentialContent content, CredentialActivity activity, ILogger<CredentialJobs> logger, TimeProvider time)
{
    public const string JobId = "credentials-cleanup";
    private const int Batch = 200;

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    [AutomaticRetry(Attempts = 0)]
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;

        var shares = await db.CredentialLinks
            .Where(l => l.Kind == CredentialLinkKind.Share && l.ContentDeletedAt == null
                && (l.RevokedAt != null || l.ExpiresAt <= now
                    || (l.ViewsUsed >= l.MaxViews && !db.CredentialSessions.Any(s => s.LinkId == l.Id && s.EndedAt == null && s.ExpiresAt > now))))
            .OrderBy(l => l.ExpiresAt)
            .Take(Batch)
            .ToListAsync(ct);
        foreach (var link in shares)
        {
            activity.Add(link, CredentialEvents.Deleted);
            await content.DeleteAllAsync(link, ct);
        }

        var received = await db.CredentialLinks
            .Where(l => l.Kind == CredentialLinkKind.Request && l.ContentDeletedAt == null && l.PurgeAt != null && l.PurgeAt <= now)
            .OrderBy(l => l.PurgeAt)
            .Take(Batch)
            .ToListAsync(ct);
        foreach (var link in received)
        {
            activity.Add(link, CredentialEvents.Purged);
            await content.DeleteAllAsync(link, ct);
            await activity.AuditAsync(link, AuditAction.Delete, "credential_data_deleted", ct: ct);
        }

        var cutoff = now.AddDays(-1);
        await db.CredentialSessions.Where(s => s.ExpiresAt < cutoff).ExecuteDeleteAsync(ct);
        await db.CredentialOtps.Where(o => o.ExpiresAt < cutoff).ExecuteDeleteAsync(ct);

        if (shares.Count + received.Count > 0)
        {
            logger.LogInformation("Credential cleanup deleted the content of {Shares} share links and {Requests} request links.", shares.Count, received.Count);
        }
    }
}
