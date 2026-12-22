using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Services;

/// <summary>Invariant: at least one active administrator must always remain.</summary>
public class AdminGuard(IUnitOfWork uow)
{
    public async Task<Guid?> AdminRoleIdAsync(CancellationToken ct)
    {
        return await uow.Role.GetAll().AsNoTracking().Where(r => r.IsSystem && r.Name == ApplicationConstant.Roles.Administrator).Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
    }

    public async Task<int> ActiveAdminsExcludingAsync(IReadOnlyCollection<Guid> excluding, CancellationToken ct)
    {
        var adminRole = await AdminRoleIdAsync(ct);
        if (adminRole is null)
        {
            return 0;
        }
        return await (from ur in uow.UserRoles
                      join u in uow.User.GetAll() on ur.UserId equals u.Id
                      where ur.RoleId == adminRole && u.Status == UserStatus.Active && !excluding.Contains(u.Id)
                      select u.Id).Distinct().CountAsync(ct);
    }

    public async Task<bool> IsAdminAsync(Guid userId, CancellationToken ct)
    {
        var adminRole = await AdminRoleIdAsync(ct);
        return adminRole is not null && await uow.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == adminRole, ct);
    }
}
