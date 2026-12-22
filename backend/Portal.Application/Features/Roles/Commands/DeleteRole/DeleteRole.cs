using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Commands.DeleteRole;

public record DeleteRoleCommand(Guid Id, Guid? ReplacementRoleId = null) : IRequest<BaseResponse>;

public class DeleteRoleHandler(IUnitOfWork uow, IPermissionVersionService versions, IAuditWriter audit, ILogger<DeleteRoleHandler> logger, GrantGuard grant) : IRequestHandler<DeleteRoleCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(DeleteRoleCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var role = await uow.Role.GetAll().FirstOrDefaultAsync(r => r.Id == request.Id, ct);
            if (role is null)
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }
            if (role.IsDefault)
            {
                response.Conflict(ErrorCode.ROLE_IS_DEFAULT);
                return response;
            }

            if (role.IsSystem)
            {
                response.Forbidden(ErrorCode.ROLE_IS_SYSTEM);
                return response;
            }
            if (!await grant.CanGrantRolesAsync([role.Id], ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }
            var memberIds = await uow.UserRoles.Where(ur => ur.RoleId == role.Id).Select(ur => ur.UserId).ToListAsync(ct);
            if (memberIds.Count > 0)
            {
                if (request.ReplacementRoleId is not { } replacementId || replacementId == role.Id)
                {
                    response.BadRequest(ErrorCode.ROLE_REPLACEMENT_REQUIRED);
                    return response;
                }

                var replacement = await uow.Role.GetAll().AsNoTracking().FirstOrDefaultAsync(r => r.Id == replacementId, ct);
                if (replacement is null)
                {
                    response.BadRequest(ErrorCode.ROLE_NOT_FOUND);
                    return response;
                }

                if (replacement.RequiresTwoFactor)
                {
                    response.BadRequest(ErrorCode.ROLE_REPLACEMENT_REQUIRED);
                    return response;
                }

                if (!await grant.CanGrantRolesAsync([replacementId], ct))
                {
                    response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                    return response;
                }

                var links = await uow.UserRoles.Where(ur => ur.RoleId == role.Id).ToListAsync(ct);
                uow.RemoveUserRoles(links);
                foreach (var userId in memberIds)
                {
                    uow.AddUserRole(userId, replacementId);
                }
            }

            var roleName = role.Name;
            uow.Role.Remove(role);
            await uow.SaveChangesAsync(ct);
            await versions.BumpAsync(memberIds, ct);
            await audit.WriteAsync(AuditAction.Delete, "Role", request.Id.ToString(), "role_deleted", new { name = roleName, movedMembers = memberIds.Count, replacement = request.ReplacementRoleId }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DeleteRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
