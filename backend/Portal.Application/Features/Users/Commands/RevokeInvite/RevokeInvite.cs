using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.RevokeInvite;

public record RevokeInviteCommand(Guid UserId) : IRequest<BaseResponse>;

/// <summary>Withdraws an invitation nobody has accepted: the link stops working and the empty account is removed.</summary>
public class RevokeInviteHandler(IUnitOfWork uow, IAuditWriter audit, ILogger<RevokeInviteHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<RevokeInviteCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RevokeInviteCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var visible = await grant.VisibleAsync(uow.User.GetAll(), Perms.UsersInvite, ct);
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
            if (user.Status != UserStatus.Pending)
            {
                response.BadRequest(ErrorCode.USER_NOT_PENDING);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            var open = await uow.Invitation.GetAll().Where(i => i.UserId == user.Id && i.UsedAt == null && i.SupersededAt == null).ToListAsync(ct);
            foreach (var invitation in open)
            {
                invitation.SupersededAt = now;
            }
            var roles = await uow.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync(ct);
            uow.RemoveUserRoles(roles);
            uow.User.Remove(user);
            await uow.SaveChangesAsync(ct);

            await audit.WriteAsync(AuditAction.Delete, "User", user.Id.ToString(), "invitation_revoked", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevokeInviteHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
