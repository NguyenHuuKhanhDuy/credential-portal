using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Auth.Queries.GetSessions;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.GetUserSecurity;

public record GetUserSecurityQuery(Guid Id) : IRequest<BaseResponse<UserSecurity>>;

public class UserSecurity
{
    public bool TwoFactorEnabled { get; set; }
    public DateTime? TwoFactorEnabledAt { get; set; }
    public DateTime? PasswordChangedAt { get; set; }
    public List<SessionDto> Sessions { get; set; } = [];
    public int FailedLoginsLast30Days { get; set; }
}

public class GetUserSecurityHandler(IUnitOfWork uow, UserScope scope, ILogger<GetUserSecurityHandler> logger, TimeProvider time) : IRequestHandler<GetUserSecurityQuery, BaseResponse<UserSecurity>>
{
    public async Task<BaseResponse<UserSecurity>> Handle(GetUserSecurityQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<UserSecurity>();
        try
        {
            var visible = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            var user = await visible.Where(u => u.Id == request.Id).Select(u => new { u.Id, u.TwoFactorEnabled, u.TwoFactorEnabledAt, u.PasswordChangedAt }).FirstOrDefaultAsync(ct);
            if (user is null)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            var live = await uow.RefreshToken.GetAll().AsNoTracking().Where(t => t.UserId == user.Id && t.RevokedAt == null && t.ExpiresAt > now).ToListAsync(ct);
            var families = live.Select(l => l.FamilyId).ToList();
            var first = await uow.RefreshToken.GetAll().AsNoTracking().Where(t => t.UserId == user.Id && families.Contains(t.FamilyId) && t.ParentId == null)
                .ToDictionaryAsync(t => t.FamilyId, t => t.CreatedAt, ct);
            var sessions = live.Select(t => new SessionDto
            {
                Id = t.FamilyId,
                DeviceLabel = t.DeviceLabel ?? "Unknown",
                DeviceKind = t.DeviceKind ?? "desktop",
                IpAddress = t.IpAddress,
                Location = t.Location,
                SignedInAt = first.GetValueOrDefault(t.FamilyId, t.CreatedAt),
                LastActiveAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt,
                Remembered = t.RememberDevice,
            }).OrderByDescending(s => s.LastActiveAt).ToList();

            var since = now.AddDays(-30);
            var userId = user.Id.ToString();
            var failed = await uow.AuditLog.GetAll().CountAsync(a => a.EntityType == "Auth" && a.EntityId == userId && a.Summary == "login_failed" && a.At >= since, ct);

            response.Ok(new UserSecurity
            {
                TwoFactorEnabled = user.TwoFactorEnabled,
                TwoFactorEnabledAt = user.TwoFactorEnabledAt,
                PasswordChangedAt = user.PasswordChangedAt,
                Sessions = sessions,
                FailedLoginsLast30Days = failed,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetUserSecurityHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
