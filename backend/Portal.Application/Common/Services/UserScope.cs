using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Services;

public class UserScope(IPermissionService permissions, IUnitOfWork uow, ICurrentUser current)
{
    public async Task<IQueryable<AppUser>> ApplyAsync(IQueryable<AppUser> query, string permissionCode, CancellationToken ct)
    {
        return await ApplyAsync(query, permissionCode, current.UserId, ct);
    }

    /// <summary>Same as the request-based overload, for work that runs without a request (background jobs) on behalf of a person.</summary>
    public async Task<IQueryable<AppUser>> ApplyAsync(IQueryable<AppUser> query, string permissionCode, Guid? actorId, CancellationToken ct)
    {
        var uid = actorId;
        if (uid is null)
        {
            return query.Where(_ => false);
        }
        var scope = await permissions.GetScopeAsync(uid.Value, permissionCode, ct);
        switch (scope)
        {
            case PermissionScope.Company:
                return query;
            case PermissionScope.Department:
                var dept = await uow.User.GetAll().AsNoTracking().Where(u => u.Id == uid.Value).Select(u => u.DepartmentId).FirstOrDefaultAsync(ct);
                return dept is null ? query.Where(u => u.Id == uid.Value) : query.Where(u => u.DepartmentId == dept);
            case PermissionScope.Own:
                return query.Where(u => u.Id == uid.Value);
            default:
                return query.Where(_ => false);
        }
    }
}
