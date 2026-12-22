using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.ResetCredentials;

public record ResetCredentialsCommand(Guid UserId, bool ResetPassword, bool ResetTwoFactor) : IRequest<BaseResponse>;

public class ResetCredentialsHandler(
    UserManager<AppUser> users,
    IUnitOfWork uow,
    UserScope scope,
    ICurrentUser current,
    IRefreshTokenService refresh,
    IPermissionVersionService versions,
    IEmailJobScheduler jobs,
    IOptions<AuthOptions> auth,
    IAuditWriter audit,
    ILogger<ResetCredentialsHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<ResetCredentialsCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ResetCredentialsCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (!request.ResetPassword && !request.ResetTwoFactor)
            {
                response.BadRequest(ErrorCode.FIELD_INVALID);
                return response;
            }

            var visible = await scope.ApplyAsync(uow.User.GetAll(), Perms.UsersView, ct);
            var target = await visible.Where(u => u.Id == request.UserId).Select(u => u.Id).FirstOrDefaultAsync(ct);
            var user = target == Guid.Empty ? null : await users.FindByIdAsync(target.ToString());
            if (user is null)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }
            if (!await grant.CanManageUserAsync(user.Id, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }
            if (user.Status == UserStatus.Pending)
            {
                response.BadRequest(ErrorCode.USER_NOT_PENDING);
                return response;
            }

            if (request.ResetTwoFactor)
            {
                await users.SetTwoFactorEnabledAsync(user, false);
                user.TwoFactorEnabledAt = null;
                await users.ResetAuthenticatorKeyAsync(user);
                user.RecoveryCodesHash = null;

                // A role that requires 2FA gives the person a fresh deadline to set it up again.
                var requires = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == user.Id && r.RequiresTwoFactor select r.Id).AnyAsync(ct);
                user.TwoFactorRequiredBy = requires ? time.GetUtcNow().UtcDateTime.AddDays(auth.Value.TwoFactorGraceDays) : null;
            }
            if (request.ResetPassword)
            {
                // A new security stamp invalidates the old password reset links; the person receives a fresh one by email.
                await users.UpdateSecurityStampAsync(user);
            }
            await users.UpdateAsync(user);

            await refresh.RevokeAllForUserAsync(user.Id, "credentials_reset", ct);
            await versions.BumpAsync([user.Id], ct);
            if (request.ResetPassword && user.Status == UserStatus.Active)
            {
                jobs.EnqueuePasswordReset(user.Id);
            }
            if (request.ResetTwoFactor && user.Status == UserStatus.Active)
            {
                jobs.EnqueueTwoFactorReset(user.Id, current.UserId);
            }
            await audit.WriteAsync(AuditAction.Security, "User", user.Id.ToString(), "credentials_reset", new { by = current.UserId, password = request.ResetPassword, twoFactor = request.ResetTwoFactor }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ResetCredentialsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
