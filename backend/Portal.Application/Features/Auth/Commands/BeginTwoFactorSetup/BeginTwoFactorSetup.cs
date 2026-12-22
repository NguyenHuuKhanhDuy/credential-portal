using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.BeginTwoFactorSetup;

public record BeginTwoFactorSetupCommand : IRequest<BaseResponse<TwoFactorSetupResponse>>;

public class TwoFactorSetupResponse
{
    public string SecretKey { get; set; } = string.Empty;
    public string OtpAuthUri { get; set; } = string.Empty;
}

public class BeginTwoFactorSetupHandler(UserManager<AppUser> users, ICurrentUser current, IOptions<AuthOptions> auth, ILogger<BeginTwoFactorSetupHandler> logger)
    : IRequestHandler<BeginTwoFactorSetupCommand, BaseResponse<TwoFactorSetupResponse>>
{
    public async Task<BaseResponse<TwoFactorSetupResponse>> Handle(BeginTwoFactorSetupCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<TwoFactorSetupResponse>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var user = await users.FindByIdAsync(uid.ToString());
            if (user is null)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            if (user.TwoFactorEnabled)
            {
                response.Conflict(ErrorCode.TWO_FACTOR_ALREADY_ENABLED);
                return response;
            }

            await users.ResetAuthenticatorKeyAsync(user);
            var key = await users.GetAuthenticatorKeyAsync(user) ?? string.Empty;
            var issuer = Uri.EscapeDataString(auth.Value.TotpIssuer);
            var label = Uri.EscapeDataString($"{auth.Value.TotpIssuer}:{user.Email}");
            response.Ok(new TwoFactorSetupResponse { SecretKey = key, OtpAuthUri = $"otpauth://totp/{label}?secret={key}&issuer={issuer}&digits=6" });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "BeginTwoFactorSetupHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
