using BuildingBlocks.Caching;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Permissions;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Services;

public class PermissionService(AppDbContext db, ICacheService cache, IPermissionVersionService versions, PermissionCatalog catalog) : IPermissionService
{
    private sealed class Snapshot
    {
        public List<string> Codes { get; set; } = [];
        public Dictionary<string, PermissionScope> Scopes { get; set; } = [];
        public List<string> Roles { get; set; } = [];
    }

    public async Task<EffectivePermissions> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var version = await versions.GetCurrentAsync(userId, ct);
        var key = ApplicationConstant.Cache.Permissions(userId, version);
        var snap = await cache.GetAsync<Snapshot>(key, ct);
        if (snap is null)
        {
            snap = await LoadAsync(userId, ct);
            await cache.SetAsync(key, snap, ApplicationConstant.Cache.PermissionsTtl, ct);
        }
        return new EffectivePermissions(snap.Codes.ToHashSet(), snap.Scopes, snap.Roles);
    }

    public async Task<bool> HasAsync(Guid userId, string code, CancellationToken ct = default)
    {
        return (await GetAsync(userId, ct)).Codes.Contains(code);
    }

    public async Task<PermissionScope?> GetScopeAsync(Guid userId, string code, CancellationToken ct = default)
    {
        var p = await GetAsync(userId, ct);
        return p.Scopes.TryGetValue(code, out var s) ? s : p.Codes.Contains(code) ? PermissionScope.Company : null;
    }

    private async Task<Snapshot> LoadAsync(Guid userId, CancellationToken ct)
    {
        var active = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.Status == UserStatus.Active, ct);
        if (!active)
        {
            // Locked or not yet activated: no permissions.
            return new Snapshot();
        }

        var roles = await (from ur in db.UserRoles
                           join r in db.Roles on ur.RoleId equals r.Id
                           where ur.UserId == userId
                           select new { r.Id, r.Name, r.IsSystem }).ToListAsync(ct);
        var snap = new Snapshot { Roles = roles.Select(r => r.Name ?? string.Empty).ToList() };

        // The system administrator role always holds every declared permission (including newly added module permissions).
        if (roles.Any(r => r.IsSystem && r.Name == ApplicationConstant.Roles.Administrator))
        {
            snap.Codes = catalog.AllCodes.ToList();
            foreach (var c in catalog.AllCodes)
            {
                snap.Scopes[c] = PermissionScope.Company;
            }
            return snap;
        }

        var roleIds = roles.Select(r => r.Id).ToList();
        var grants = await db.RolePermissions.AsNoTracking().Where(rp => roleIds.Contains(rp.RoleId)).ToListAsync(ct);
        foreach (var g in grants.Where(g => catalog.Contains(g.PermissionCode)))
        {
            if (!snap.Codes.Contains(g.PermissionCode))
            {
                snap.Codes.Add(g.PermissionCode);
            }
            var scope = g.Scope ?? PermissionScope.Company;
            // Several roles granting the same permission: use the widest scope.
            if (!snap.Scopes.TryGetValue(g.PermissionCode, out var cur) || scope > cur)
            {
                snap.Scopes[g.PermissionCode] = scope;
            }
        }
        return snap;
    }
}
