using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;

namespace Portal.Application.Common.Services;

public record IssuedSession(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, bool Remember);

public class SessionIssuer(IUnitOfWork uow, IJwtTokenService jwt, IRefreshTokenService refresh, IPermissionService permissions, TimeProvider time)
{
    public async Task<IReadOnlyList<string>> RolesOfAsync(Guid userId, CancellationToken ct)
    {
        return await (from ur in uow.UserRoles
                   join r in uow.Role.GetAll() on ur.RoleId equals r.Id
                   where ur.UserId == userId
                   select r.Name!).ToListAsync(ct);
    }

    /// <summary>Administrator roles must enable 2FA by the deadline; afterwards the person only gets the staff scope until they do.</summary>
    public async Task<bool> TwoFactorOverdueAsync(AppUser user, CancellationToken ct)
    {
        if (user.TwoFactorEnabled || user.TwoFactorRequiredBy is not { } deadline || deadline > time.GetUtcNow().UtcDateTime)
        {
            return false;
        }
        return await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == user.Id && r.RequiresTwoFactor select r.Id).AnyAsync(ct);
    }

    public async Task<IssuedSession> IssueNewAsync(AppUser user, bool remember, CancellationToken ct)
    {
        var rt = await refresh.IssueNewSessionAsync(user, remember, ct);
        return await BuildAsync(user, rt, remember, ct);
    }

    public async Task<IssuedSession> BuildAsync(AppUser user, IssuedRefreshToken rt, bool remember, CancellationToken ct)
    {
        var roles = await RolesOfAsync(user.Id, ct);
        var perms = await permissions.GetAsync(user.Id, ct);
        var staffOnly = perms.Codes.Count == 0 || await TwoFactorOverdueAsync(user, ct);
        var access = jwt.CreateAccessToken(user, roles, rt.Entity.FamilyId, staffOnly);
        return new IssuedSession(access.Value, access.ExpiresAt, rt.RawToken, rt.Entity.ExpiresAt, remember);
    }
}
