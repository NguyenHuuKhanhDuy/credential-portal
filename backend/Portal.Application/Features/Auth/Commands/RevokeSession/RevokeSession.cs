using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.RevokeSession;

public record RevokeSessionCommand(Guid SessionId) : IRequest<BaseResponse>;

public class RevokeSessionHandler(IUnitOfWork uow, ICurrentUser current, IRefreshTokenService refresh, IAuditWriter audit, ILogger<RevokeSessionHandler> logger) : IRequestHandler<RevokeSessionCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RevokeSessionCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var owns = await uow.RefreshToken.GetAll().AnyAsync(t => t.UserId == uid && t.FamilyId == request.SessionId && t.RevokedAt == null, ct);
            if (!owns)
            {
                response.NotFound(ErrorCode.SESSION_NOT_FOUND);
                return response;
            }
            await refresh.RevokeFamilyAsync(request.SessionId, "revoked_by_user", ct);
            await audit.WriteAsync(AuditAction.Security, "Session", request.SessionId.ToString(), "session_revoked", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevokeSessionHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
