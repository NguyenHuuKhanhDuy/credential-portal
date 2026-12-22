using Portal.Application.Common;
using Portal.Application.Permissions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Options;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.ChangeUserRoles;

public record ChangeUserRolesCommand(Guid UserId, List<Guid> RoleIds, int? Version = null) : IRequest<BaseResponse>;

public class ChangeUserRolesValidator : AbstractValidator<ChangeUserRolesCommand>
{
    public ChangeUserRolesValidator()
    {
        RuleFor(x => x.RoleIds).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
    }
}

public class ChangeUserRolesHandler(IUnitOfWork uow, ICurrentUser currentUser, AdminGuard guard, IPermissionVersionService versions, IOptions<AuthOptions> auth, IAuditWriter audit, ILogger<ChangeUserRolesHandler> logger, TimeProvider time, GrantGuard grant)
    : IRequestHandler<ChangeUserRolesCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ChangeUserRolesCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (currentUser.UserId == request.UserId)
            {
                response.Forbidden(ErrorCode.ROLE_SELF_CHANGE);
                return response;
            }

            var visible = await grant.VisibleAsync(uow.User.GetAll(), Perms.UsersAssignRole, ct);
            var user = await visible.FirstOrDefaultAsync(u => u.Id == request.UserId, ct);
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

            RecordVersion.Ensure(user, request.Version);
            var wanted = request.RoleIds.Distinct().ToList();
            var roles = await uow.Role.GetAll().Where(r => wanted.Contains(r.Id)).ToListAsync(ct);
            if (roles.Count != wanted.Count)
            {
                response.BadRequest(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }

            if (!await grant.CanGrantRolesAsync(wanted, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            var adminRole = await guard.AdminRoleIdAsync(ct);
            var wasAdmin = adminRole is not null && await guard.IsAdminAsync(user.Id, ct);
            var willBeAdmin = adminRole is not null && wanted.Contains(adminRole.Value);
            if (wasAdmin && !willBeAdmin && user.Status == UserStatus.Active && await guard.ActiveAdminsExcludingAsync([user.Id], ct) < 1)
            {
                response.Conflict(ErrorCode.LAST_ADMIN);
                return response;
            }

            var current = await uow.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync(ct);
            uow.RemoveUserRoles(current.Where(c => !wanted.Contains(c.RoleId)));
            foreach (var rid in wanted.Where(w => current.All(c => c.RoleId != w)))
            {
                uow.AddUserRole(user.Id, rid);
            }

            // Roles that require 2FA: set a deadline if none exists.
            if (roles.Any(r => r.RequiresTwoFactor) && !user.TwoFactorEnabled && user.TwoFactorRequiredBy is null)
            {
                user.TwoFactorRequiredBy = time.GetUtcNow().UtcDateTime.AddDays(auth.Value.TwoFactorGraceDays);
            }

            await uow.SaveChangesAsync(ct);
            await versions.BumpAsync([user.Id], ct);
            await audit.WriteAsync(AuditAction.Security, "User", user.Id.ToString(), "user_roles_changed", new { roles = wanted }, ct: ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ChangeUserRolesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
