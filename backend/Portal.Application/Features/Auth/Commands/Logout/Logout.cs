using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.Logout;

public record LogoutCommand(string? RawRefreshToken) : IRequest<BaseResponse>;

public class LogoutHandler(IRefreshTokenService refresh, ILogger<LogoutHandler> logger) : IRequestHandler<LogoutCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(LogoutCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            // Idempotent: a missing or invalid token still counts as signed out.
            if (!string.IsNullOrWhiteSpace(request.RawRefreshToken))
            {
                var token = await refresh.FindByRawAsync(request.RawRefreshToken, ct);
                if (token is not null)
                {
                    await refresh.RevokeFamilyAsync(token.FamilyId, "logout", ct);
                }
            }
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "LogoutHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
