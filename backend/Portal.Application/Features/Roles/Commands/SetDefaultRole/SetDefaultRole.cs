using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Commands.SetDefaultRole;

public record SetDefaultRoleCommand(Guid Id) : IRequest<BaseResponse>;

public class SetDefaultRoleHandler(IUnitOfWork uow, IAuditWriter audit, ILogger<SetDefaultRoleHandler> logger, GrantGuard grant) : IRequestHandler<SetDefaultRoleCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(SetDefaultRoleCommand request, CancellationToken ct)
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

            if (!await grant.CanGrantRolesAsync([role.Id], ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            if (role.RequiresTwoFactor)
            {
                response.BadRequest(ErrorCode.ROLE_DEFAULT_INVALID);
                return response;
            }

            if (role.IsDefault)
            {
                response.Ok();
                return response;
            }

            var current = await uow.Role.GetAll().Where(r => r.IsDefault).ToListAsync(ct);
            foreach (var other in current)
            {
                other.IsDefault = false;
            }

            // The unique index allows one default only, so the old flag is cleared and saved first.
            await uow.SaveChangesAsync(ct);
            role.IsDefault = true;
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Update, "Role", role.Id.ToString(), "role_default_changed", new { name = role.Name }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SetDefaultRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
