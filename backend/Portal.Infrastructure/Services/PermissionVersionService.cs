using BuildingBlocks.Caching;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Services;

public class PermissionVersionService(AppDbContext db, ICacheService cache, ICurrentUser current, IRealtimePublisher realtime, TimeProvider time) : IPermissionVersionService
{
    public async Task BumpAsync(IEnumerable<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return;
        }
        await db.Users.Where(u => ids.Contains(u.Id)).ExecuteUpdateAsync(s => s.SetProperty(u => u.PermVersion, u => u.PermVersion + 1), ct);
        foreach (var id in ids)
        {
            await cache.RemoveAsync(ApplicationConstant.Cache.PermVersion(id), ct);
        }
        var by = current.UserId is null ? null : current.DisplayName;
        await realtime.PermissionsChangedAsync(ids, by, time.GetUtcNow().UtcDateTime);
    }

    public async Task<int> GetCurrentAsync(Guid userId, CancellationToken ct = default)
    {
        var key = ApplicationConstant.Cache.PermVersion(userId);
        var cached = await cache.GetAsync<int?>(key, ct);
        if (cached is not null)
        {
            return cached.Value;
        }
        var v = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => (int?)u.PermVersion).FirstOrDefaultAsync(ct);
        if (v is null)
        {
            return 0;
        }
        await cache.SetAsync<int?>(key, v, ApplicationConstant.Cache.PermVersionTtl, ct);
        return v.Value;
    }
}
