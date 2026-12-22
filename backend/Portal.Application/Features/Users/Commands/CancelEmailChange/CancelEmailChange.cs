using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.CancelEmailChange;

public record CancelEmailChangeCommand(Guid UserId) : IRequest<BaseResponse>;

public class CancelEmailChangeHandler(IUnitOfWork uow, UserScope scope, IAuditWriter audit, ILogger<CancelEmailChangeHandler> logger, TimeProvider time, GrantGuard grant)
    : IRequestHandler<CancelEmailChangeCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(CancelEmailChangeCommand request, CancellationToken ct)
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
            if (pending.Count == 0)
            {
                response.NotFound(ErrorCode.EMAIL_CHANGE_NOT_FOUND);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            foreach (var p in pending)
            {
                p.SupersededAt = now;
            }
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Update, "User", user.Id.ToString(), "email_change_cancelled", new { newEmail = pending[0].NewEmail }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "CancelEmailChangeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
