using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.ResendEmailChange;

public record ResendEmailChangeCommand(Guid UserId) : IRequest<BaseResponse>;

public class ResendEmailChangeHandler(IUnitOfWork uow, UserScope scope, IInvitationTokenService tokens, IEmailJobScheduler jobs, ICurrentUser current, IOptions<AuthOptions> auth, IAuditWriter audit, ILogger<ResendEmailChangeHandler> logger, TimeProvider time, GrantGuard grant)
    : IRequestHandler<ResendEmailChangeCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ResendEmailChangeCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var visible = await scope.ApplyAsync(uow.User.GetAll(), Perms.UsersEdit, ct);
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

            var pending = await uow.EmailChange.GetAll().Where(c => c.UserId == user.Id && c.UsedAt == null && c.SupersededAt == null).ToListAsync(ct);
            var latest = pending.OrderByDescending(c => c.CreatedAt).FirstOrDefault();
            if (latest is null)
            {
                response.NotFound(ErrorCode.EMAIL_CHANGE_NOT_FOUND);
                return response;
            }

            // Only one link stays valid: the older one is replaced by a fresh one with a new 24 hour window.
            var now = time.GetUtcNow().UtcDateTime;
            foreach (var p in pending)
            {
                p.SupersededAt = now;
            }
            var change = new EmailChange { Id = Guid.NewGuid(), UserId = user.Id, NewEmail = latest.NewEmail, CreatedAt = now, ExpiresAt = now.AddHours(auth.Value.EmailChangeHours), RequestedBy = current.UserId };
            change.TokenHash = tokens.Hash(tokens.Create(change.Id));
            uow.EmailChange.Add(change);
            await uow.SaveChangesAsync(ct);

            jobs.EnqueueEmailChange(change.Id);
            await audit.WriteAsync(AuditAction.Update, "User", user.Id.ToString(), "email_change_resent", new { newEmail = change.NewEmail }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ResendEmailChangeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
