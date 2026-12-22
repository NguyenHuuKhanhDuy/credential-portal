using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.RevokeUserSessions;

/// <summary>Signs a person out of one device (SessionId) or all devices (SessionId null).</summary>
public record RevokeUserSessionsCommand(Guid UserId, Guid? SessionId) : IRequest<BaseResponse>;

public class RevokeUserSessionsHandler(IUnitOfWork uow, UserScope scope, IRefreshTokenService refresh, IAuditWriter audit, ILogger<RevokeUserSessionsHandler> logger, GrantGuard grant) : IRequestHandler<RevokeUserSessionsCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RevokeUserSessionsCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var visible = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            if (!await visible.AnyAsync(u => u.Id == request.UserId, ct))
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            if (!await grant.CanManageUserAsync(request.UserId, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            if (request.SessionId is { } sessionId)
            {
                var owned = await uow.RefreshToken.GetAll().AnyAsync(t => t.UserId == request.UserId && t.FamilyId == sessionId, ct);
                if (!owned)
                {
                    response.NotFound(ErrorCode.SESSION_NOT_FOUND);
                    return response;
                }
                await refresh.RevokeFamilyAsync(sessionId, "revoked_by_admin", ct);
            }
            else
            {
                await refresh.RevokeAllForUserAsync(request.UserId, "revoked_by_admin", ct);
            }

            await audit.WriteAsync(AuditAction.Security, "User", request.UserId.ToString(), request.SessionId is null ? "sessions_revoked_all" : "session_revoked", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevokeUserSessionsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
