using Portal.Application.Common;
using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Application.Features.Roles.Commands.CreateRole;
using Portal.Application.Features.Roles.Queries.GetRole;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Commands.UpdateRole;

public record UpdateRoleCommand(Guid Id, string Name, string? Description, List<RolePermissionDto> Permissions, string? Audience = null, int? Version = null) : IRequest<BaseResponse>;

public class UpdateRoleValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleValidator()
    {
        RuleFor(x => x.Name).RequiredField().MaximumLength(40).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Description).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Permissions).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
    }
}

public class UpdateRoleHandler(IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, IPermissionVersionService versions, PermissionCatalog catalog, IAuditWriter audit, IUserNotifier notifications, ILogger<UpdateRoleHandler> logger, GrantGuard grant)
    : IRequestHandler<UpdateRoleCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateRoleCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var role = await uow.Role.GetAll().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == request.Id, ct);
            if (role is null)
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }
            if (role.IsSystem)
            {
                response.Forbidden(ErrorCode.ROLE_IS_SYSTEM);
                return response;
            }

            RecordVersion.Ensure(role, request.Version);
            var name = request.Name.Trim();
            if (await uow.Role.GetAll().AnyAsync(r => r.Id != role.Id && r.NormalizedName == name.ToUpper(), ct))
            {
                response.Conflict(ErrorCode.ROLE_NAME_EXISTS);
                return response;
            }
            if (RolePermissionMapper.Validate(catalog, request.Permissions) is { } err)
            {
                response.BadRequest(err);
                return response;
            }

            // Prevent the caller from removing their own ability to manage roles through this role.
            if (current.UserId is { } me)
            {
                var mine = await permissions.GetAsync(me, ct);
                var heldElsewhere = await (from ur in uow.UserRoles join rp in uow.RolePermission.GetAll() on ur.RoleId equals rp.RoleId
                                           where ur.UserId == me && ur.RoleId != role.Id && rp.PermissionCode == Perms.RolesManage select rp.Id).AnyAsync(ct)
                                    || mine.Roles.Contains(Constants.ApplicationConstant.Roles.Administrator);
                var inThisRole = await uow.UserRoles.AnyAsync(ur => ur.UserId == me && ur.RoleId == role.Id, ct);
                if (inThisRole && !heldElsewhere && request.Permissions.All(p => p.Code != Perms.RolesManage))
                {
                    response.Conflict(ErrorCode.SELF_LOCKOUT);
                    return response;
                }
            }

            var permissionsToSave = request.Permissions;
            var audience = request.Audience is null ? RoleAudience.Normalize(role.Audience) : RoleAudience.Normalize(request.Audience);
            if (audience == RoleAudience.Staff)
            {
                permissionsToSave = RolePermissionMapper.WithoutAdminPermissions(catalog, permissionsToSave);
            }

            if (!await grant.CanGrantRolesAsync([role.Id], ct)
                || !await grant.CoversAsync(RolePermissionMapper.ToEntities(role.Id, catalog, permissionsToSave).Select(p => (p.PermissionCode, p.Scope)), ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            role.Audience = audience;
            role.Name = name;
            role.NormalizedName = name.ToUpperInvariant();
            role.Description = request.Description?.Trim();
            uow.RolePermission.RemoveRange(role.Permissions.ToList());
            uow.RolePermission.AddRange(RolePermissionMapper.ToEntities(role.Id, catalog, permissionsToSave));
            await uow.SaveChangesAsync(ct);

            // Bump perm_version for all members so the new permissions apply immediately, not after the access token expires.
            var memberIds = await uow.UserRoles.Where(ur => ur.RoleId == role.Id).Select(ur => ur.UserId).ToListAsync(ct);
            await versions.BumpAsync(memberIds, ct);
            await audit.WriteAsync(AuditAction.Security, "Role", role.Id.ToString(), "role_permissions_changed", new { permissions = permissionsToSave, audience }, ct: ct);
            await notifications.PublishAsync(NotificationTypes.RolePermissionsChanged, new Dictionary<string, string> { ["actor"] = current.DisplayName, ["role"] = role.Name ?? string.Empty }, $"/admin/roles/{role.Id}", current.UserId, ct: ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
