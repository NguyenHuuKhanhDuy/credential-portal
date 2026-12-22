using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Notifications;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Jobs;

public class HangfireExportJobScheduler(IBackgroundJobClient client) : IExportJobScheduler
{
    public void EnqueueUsers(Guid actorId, UserExportFilter filter)
    {
        client.Enqueue<ExportJobs>(j => j.RunUsersAsync(actorId, filter));
    }

    public void EnqueueAudit(Guid actorId, AuditExportFilter filter)
    {
        client.Enqueue<ExportJobs>(j => j.RunAuditAsync(actorId, filter));
    }
}

/// <summary>Prepares large exports: stores the file for the person who asked and tells them in Notifications.</summary>
public class ExportJobs(AppDbContext db, ExportService exports, IUserNotifier notifier, IAuditWriter audit, IOptions<JobsOptions> options, ILogger<ExportJobs> logger, TimeProvider time, IRealtimePublisher realtime)
{
    [AutomaticRetry(Attempts = 1)]
    public async Task RunUsersAsync(Guid actorId, UserExportFilter filter)
    {
        var file = await exports.BuildUsersAsync(actorId, filter, CancellationToken.None);
        await FinishAsync(actorId, "users", "User", "export_users", file);
    }

    [AutomaticRetry(Attempts = 1)]
    public async Task RunAuditAsync(Guid actorId, AuditExportFilter filter)
    {
        var file = await exports.BuildAuditAsync(filter, CancellationToken.None);
        await FinishAsync(actorId, "audit", "AuditLog", "export_audit", file);
    }

    private async Task FinishAsync(Guid actorId, string kind, string entityType, string summary, ExportedCsv file)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var row = new ExportFile
        {
            Id = Guid.NewGuid(),
            OwnerId = actorId,
            FileName = file.FileName,
            Rows = file.Rows,
            Content = file.Content,
            CreatedAt = now,
            ExpiresAt = now.AddHours(options.Value.Export.LinkHours),
        };
        db.ExportFiles.Add(row);
        await db.SaveChangesAsync();

        var name = await db.Users.AsNoTracking().Where(u => u.Id == actorId).Select(u => u.FullName).FirstOrDefaultAsync();
        await audit.WriteAsync(AuditAction.Export, entityType, null, summary, new { count = file.Rows, background = true }, actorId, name ?? "system");
        var args = new Dictionary<string, string> { ["kind"] = kind, ["rows"] = file.Rows.ToString(), ["hours"] = options.Value.Export.LinkHours.ToString() };
        await notifier.PublishAsync(NotificationTypes.ExportReady, args, $"/admin/exports/{row.Id}", null, [actorId]);
        // The person asked for this file, so they are told even when they turned the notification off.
        await realtime.ExportReadyAsync(actorId, new RealtimeExport(row.Id, row.FileName, row.Content.LongLength, options.Value.Export.LinkHours));
        logger.LogInformation("Export {Kind} prepared with {Rows} rows", kind, file.Rows);
    }
}
