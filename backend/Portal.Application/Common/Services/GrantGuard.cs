using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Features.Users.Import;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Services;

/// <summary>
/// Stops privilege escalation: nobody hands out, edits or takes over more than they hold themselves.
/// The system administrator role, and the accounts holding it, are reserved to administrators.
/// </summary>
public class GrantGuard(IPermissionService permissions, PermissionCatalog catalog, IUnitOfWork uow, ICurrentUser current, AdminGuard admins, UserScope scope)
{
    /// <summary>True when the caller holds every listed permission with at least the same scope.</summary>
    public async Task<bool> CoversAsync(IEnumerable<(string Code, PermissionScope? Scope)> grants, CancellationToken ct)
    {
        if (current.UserId is not { } me)
        {
            return false;
        }

        if (await admins.IsAdminAsync(me, ct))
        {
            return true;
        }

        var mine = await permissions.GetAsync(me, ct);
        foreach (var (code, wanted) in grants)
        {
            var definition = catalog.Find(code);
            if (definition is null)
            {
                continue;
            }

            if (!mine.Codes.Contains(code))
            {
                return false;
            }

            if (definition.SupportsScope)
            {
                var held = mine.Scopes.TryGetValue(code, out var s) ? s : PermissionScope.Own;
                if (held < (wanted ?? PermissionScope.Company))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>True when the caller may give out (or edit, or remove) every one of these roles.</summary>
    public async Task<bool> CanGrantRolesAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken ct)
    {
        if (current.UserId is not { } me)
        {
            return false;
        }

        if (await admins.IsAdminAsync(me, ct))
        {
            return true;
        }

        var adminRole = await admins.AdminRoleIdAsync(ct);
        if (adminRole is not null && roleIds.Contains(adminRole.Value))
        {
            return false;
        }

        var grants = await uow.RolePermission.GetAll().AsNoTracking().Where(p => roleIds.Contains(p.RoleId)).Select(p => new { p.PermissionCode, p.Scope }).ToListAsync(ct);
        return await CoversAsync(grants.Select(g => (g.PermissionCode, g.Scope)), ct);
    }

    /// <summary>True for the caller's own account, or for a person who holds nothing the caller does not hold.</summary>
    public async Task<bool> CanManageUserAsync(Guid userId, CancellationToken ct)
    {
        if (current.UserId == userId)
        {
            return true;
        }

        var roleIds = await uow.UserRoles.Where(ur => ur.UserId == userId).Select(ur => ur.RoleId).ToListAsync(ct);
        return await CanGrantRolesAsync(roleIds, ct);
    }

    /// <summary>The people the caller may act on: what they can see, narrowed further by the scope of the action itself.</summary>
    public async Task<IQueryable<AppUser>> VisibleAsync(IQueryable<AppUser> query, string actionPermission, CancellationToken ct)
    {
        var visible = await scope.ApplyAsync(query, Perms.UsersView, ct);
        return await scope.ApplyAsync(visible, actionPermission, ct);
    }

    /// <summary>The roles the caller may give out, edit or remove. Same rule as CanGrantRolesAsync, for a whole list at once.</summary>
    public async Task<HashSet<Guid>> AssignableRoleIdsAsync(CancellationToken ct)
    {
        var result = new HashSet<Guid>();
        if (current.UserId is not { } me)
        {
            return result;
        }

        var roleIds = await uow.Role.GetAll().AsNoTracking().Select(r => r.Id).ToListAsync(ct);
        if (await admins.IsAdminAsync(me, ct))
        {
            result.UnionWith(roleIds);
            return result;
        }

        var adminRole = await admins.AdminRoleIdAsync(ct);
        var grants = await uow.RolePermission.GetAll().AsNoTracking().Select(p => new { p.RoleId, p.PermissionCode, p.Scope }).ToListAsync(ct);
        var byRole = grants.ToLookup(g => g.RoleId);
        foreach (var roleId in roleIds.Where(id => id != adminRole))
        {
            if (await CoversAsync(byRole[roleId].Select(g => (g.PermissionCode, g.Scope)), ct))
            {
                result.Add(roleId);
            }
        }

        return result;
    }

    /// <summary>Of these people, the ones the caller may manage.</summary>
    public async Task<HashSet<Guid>> ManageableUserIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct)
    {
        var assignable = await AssignableRoleIdsAsync(ct);
        var assignments = await uow.UserRoles.Where(ur => userIds.Contains(ur.UserId)).Select(ur => new { ur.UserId, ur.RoleId }).ToListAsync(ct);
        var beyond = assignments.Where(a => !assignable.Contains(a.RoleId)).Select(a => a.UserId).ToHashSet();
        return userIds.Where(id => id == current.UserId || !beyond.Contains(id)).ToHashSet();
    }

    /// <summary>
    /// Limited is true when the caller sees or edits only part of the company; they may then place people in their own department only.
    /// </summary>
    public async Task<(bool Limited, Guid? OwnDepartmentId)> DepartmentLimitAsync(CancellationToken ct)
    {
        if (current.UserId is not { } me)
        {
            return (true, null);
        }

        var view = await permissions.GetScopeAsync(me, Perms.UsersView, ct);
        var edit = await permissions.GetScopeAsync(me, Perms.UsersEdit, ct);
        var limited = (view is not null && view < PermissionScope.Company) || (edit is not null && edit < PermissionScope.Company);
        var mine = await uow.User.GetAll().AsNoTracking().Where(u => u.Id == me).Select(u => u.DepartmentId).FirstOrDefaultAsync(ct);
        return (limited, mine);
    }

    /// <summary>Null for an administrator: a file is then only checked against the data itself.</summary>
    public async Task<ImportLimits?> ImportLimitsAsync(CancellationToken ct)
    {
        if (current.UserId is { } me && await admins.IsAdminAsync(me, ct))
        {
            return null;
        }

        var assignable = await AssignableRoleIdsAsync(ct);
        var names = await uow.Role.GetAll().AsNoTracking().Where(r => assignable.Contains(r.Id)).Select(r => r.Name!).ToListAsync(ct);
        var limit = await DepartmentLimitAsync(ct);
        HashSet<string>? codes = null;
        if (limit.Limited)
        {
            var own = await uow.Department.GetAll().AsNoTracking().Where(d => d.Id == limit.OwnDepartmentId).Select(d => d.Code).ToListAsync(ct);
            codes = own.Select(c => c.ToUpperInvariant()).ToHashSet();
        }

        return new ImportLimits(names.Select(UserImport.Fold).ToHashSet(), codes);
    }

    /// <summary>A caller limited to a department or to themselves may only leave a department unchanged or set their own.</summary>
    public async Task<bool> CanPlaceInDepartmentAsync(Guid? departmentId, Guid? currentDepartmentId, CancellationToken ct)
    {
        if (current.UserId is null)
        {
            return false;
        }

        if (departmentId == currentDepartmentId)
        {
            return true;
        }

        var limit = await DepartmentLimitAsync(ct);
        return !limit.Limited || departmentId == limit.OwnDepartmentId;
    }
}
