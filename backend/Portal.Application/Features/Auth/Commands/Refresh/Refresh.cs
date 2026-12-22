using System.Text.Json.Serialization;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.Refresh;

public record RefreshCommand(string? RawRefreshToken) : IRequest<BaseResponse<RefreshResponse>>;

public class RefreshResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    [JsonIgnore] public IssuedSession? Session { get; set; }
}

public class RefreshHandler(IRefreshTokenService refresh, SessionIssuer issuer, IAuditWriter audit, ILogger<RefreshHandler> logger)
    : IRequestHandler<RefreshCommand, BaseResponse<RefreshResponse>>
{
    public async Task<BaseResponse<RefreshResponse>> Handle(RefreshCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<RefreshResponse>();
        try
        {
            if (string.IsNullOrWhiteSpace(request.RawRefreshToken))
            {
                response.Unauthorized(ErrorCode.AUTH_REFRESH_INVALID);
                return response;
            }
            var rotated = await refresh.RotateAsync(request.RawRefreshToken, ct);
            if (!rotated.Ok || rotated.Token is null || rotated.User is null)
            {
                if (rotated.FailureReason == "reuse")
                {
                    await audit.WriteAsync(AuditAction.Security, "Auth", null, "refresh_reuse_detected", ct: ct);
                }
                response.Unauthorized(ErrorCode.AUTH_REFRESH_INVALID);
                return response;
            }
            var session = await issuer.BuildAsync(rotated.User, rotated.Token, rotated.Token.Entity.RememberDevice, ct);
            response.Ok(new RefreshResponse { AccessToken = session.AccessToken, AccessTokenExpiresAt = session.AccessTokenExpiresAt, Session = session });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RefreshHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
