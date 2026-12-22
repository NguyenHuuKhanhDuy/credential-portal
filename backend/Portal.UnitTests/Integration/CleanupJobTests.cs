using Hangfire;
using Hangfire.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Jobs;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class CleanupJobTests(ApiFactory factory)
{
    private static AuditLog Audit(string marker, int daysAgo)
    {
        return new AuditLog { Id = Guid.NewGuid(), At = DateTime.UtcNow.AddDays(-daysAgo), ActorName = "test", Action = AuditAction.Update, EntityType = marker };
    }

    private static RefreshToken Token(string marker, int expiresDaysAgo, int? revokedDaysAgo = null)
    {
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FamilyId = Guid.NewGuid(),
            TokenHash = marker + Guid.NewGuid().ToString("N"),
            CreatedAt = DateTime.UtcNow.AddDays(-expiresDaysAgo - 7),
            ExpiresAt = DateTime.UtcNow.AddDays(-expiresDaysAgo),
            RevokedAt = revokedDaysAgo is null ? null : DateTime.UtcNow.AddDays(-revokedDaysAgo.Value),
        };
    }

    [Fact]
    public async Task Run_RemovesOnlyRowsOlderThanTheRetention_AndWritesOneAuditEntry()
    {
        var marker = "cleanup-" + Guid.NewGuid().ToString("N")[..8];
        using (var seedScope = factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditLogs.AddRange(Audit(marker, 400), Audit(marker, 370), Audit(marker, 10), Audit(marker, 0));
            db.RefreshTokens.AddRange(
                Token(marker, 40),
                Token(marker, 100, 45),
                Token(marker, 5, 40),
                Token(marker, 5),
                Token(marker, -3));
            var userId = await db.Users.Select(u => u.Id).FirstAsync();
            db.Notifications.AddRange(
                new Notification { Id = Guid.NewGuid(), UserId = userId, Type = marker, CreatedAt = DateTime.UtcNow.AddDays(-100) },
                new Notification { Id = Guid.NewGuid(), UserId = userId, Type = marker, CreatedAt = DateTime.UtcNow.AddDays(-10) });
            await db.SaveChangesAsync();
        }

        using (var runScope = factory.Services.CreateScope())
        {
            await runScope.ServiceProvider.GetRequiredService<CleanupJobs>().RunAsync();
        }

        using var checkScope = factory.Services.CreateScope();
        var check = checkScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(2, await check.AuditLogs.CountAsync(a => a.EntityType == marker));
        Assert.Equal(2, await check.RefreshTokens.CountAsync(t => t.TokenHash.StartsWith(marker)));
        Assert.Equal(1, await check.Notifications.CountAsync(n => n.Type == marker));
        Assert.True(await check.AuditLogs.AnyAsync(a => a.EntityType == "Cleanup" && a.ActorName == "system"));
    }

    [Fact]
    public async Task RegisterRecurringJobs_StoresTheDailyJob()
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.RegisterRecurringJobs();
        var storage = scope.ServiceProvider.GetRequiredService<JobStorage>();
        using var connection = storage.GetConnection();
        var job = connection.GetRecurringJobs().Single(j => j.Id == CleanupJobs.JobId);
        Assert.Equal("0 3 * * *", job.Cron);
    }
}
