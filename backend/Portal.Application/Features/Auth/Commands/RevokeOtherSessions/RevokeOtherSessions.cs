using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.RevokeOtherSessions;

public record RevokeOtherSessionsCommand : IRequest<BaseResponse>;

public class RevokeOtherSessionsHandler(IUnitOfWork uow, ICurrentUser current, IAuditWriter audit, ILogger<RevokeOtherSessionsHandler> logger, TimeProvider time) : IRequestHandler<RevokeOtherSessionsCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RevokeOtherSessionsCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var now = time.GetUtcNow().UtcDateTime;
            var keep = current.SessionId;
            var rows = uow.RefreshToken.GetAll().Where(t => t.UserId == uid && t.RevokedAt == null && t.FamilyId != keep).ToList();
            foreach (var t in rows) { t.RevokedAt = now; t.RevokedReason = "revoked_by_user"; }
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Security, "Session", null, "sessions_revoked_others", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevokeOtherSessionsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
