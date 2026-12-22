using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.ResendInvite;

public record ResendInviteCommand(Guid UserId) : IRequest<BaseResponse>;

public class ResendInviteHandler(IUnitOfWork uow, IInvitationTokenService tokens, IEmailJobScheduler jobs, ICurrentUser current, IOptions<AuthOptions> auth, IAuditWriter audit, ILogger<ResendInviteHandler> logger, TimeProvider time, GrantGuard grant)
    : IRequestHandler<ResendInviteCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ResendInviteCommand request, CancellationToken ct)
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

            // Older invitations become invalid: only one link is valid per person.
            var now = time.GetUtcNow().UtcDateTime;
            var old = await uow.Invitation.GetAll().Where(i => i.UserId == user.Id && i.UsedAt == null && i.SupersededAt == null).ToListAsync(ct);
            foreach (var o in old)
            {
                o.SupersededAt = now;
            }
            var inv = new Invitation { Id = Guid.NewGuid(), UserId = user.Id, CreatedAt = now, ExpiresAt = now.AddDays(auth.Value.InvitationDays), InvitedBy = current.UserId };
            inv.TokenHash = tokens.Hash(tokens.Create(inv.Id));
            uow.Invitation.Add(inv);
            await uow.SaveChangesAsync(ct);

            jobs.EnqueueInvitation(user.Id, inv.Id);
            await audit.WriteAsync(AuditAction.Update, "User", user.Id.ToString(), "invitation_resent", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ResendInviteHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
