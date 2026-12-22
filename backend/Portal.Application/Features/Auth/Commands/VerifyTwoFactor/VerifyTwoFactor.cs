using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Auth.Commands.Login;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.VerifyTwoFactor;

public record VerifyTwoFactorCommand(string ChallengeToken, string Code, bool UseRecoveryCode) : IRequest<BaseResponse<LoginResponse>>;

public class VerifyTwoFactorValidator : AbstractValidator<VerifyTwoFactorCommand>
{
    public VerifyTwoFactorValidator()
    {
        RuleFor(x => x.ChallengeToken).RequiredField();
        RuleFor(x => x.Code).RequiredField().MaximumLength(32).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class VerifyTwoFactorHandler(UserManager<AppUser> users, SessionIssuer issuer, IJwtTokenService jwt, IAuditWriter audit, ILogger<VerifyTwoFactorHandler> logger, TimeProvider time)
    : IRequestHandler<VerifyTwoFactorCommand, BaseResponse<LoginResponse>>
{
    public async Task<BaseResponse<LoginResponse>> Handle(VerifyTwoFactorCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<LoginResponse>();
        try
        {
            var challenge = jwt.ReadTwoFactorChallenge(request.ChallengeToken);
            if (challenge is null)
            {
                response.Unauthorized(ErrorCode.AUTH_2FA_CHALLENGE_INVALID);
                return response;
            }

            var user = await users.FindByIdAsync(challenge.Value.UserId.ToString());
            if (user is null || user.Status != UserStatus.Active)
            {
                response.Unauthorized(ErrorCode.AUTH_2FA_CHALLENGE_INVALID);
                return response;
            }
            if (await users.IsLockedOutAsync(user))
            {
                response.Locked(ErrorCode.AUTH_TEMP_LOCKED);
                response.Data = new LoginResponse { RetryAfterSeconds = (int)Math.Max(1, LockoutTiming.Remaining(user.LockoutEnd, time).TotalSeconds) };
                return response;
            }

            var code = request.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
            var ok = request.UseRecoveryCode
                ? (await users.RedeemTwoFactorRecoveryCodeAsync(user, request.Code.Trim())).Succeeded
                : await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);
            if (!ok)
            {
                await users.AccessFailedAsync(user);
                await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "2fa_failed", actorId: user.Id, actorName: user.FullName, ct: ct);
                response.Unauthorized(ErrorCode.AUTH_2FA_INVALID);
                return response;
            }

            await users.ResetAccessFailedCountAsync(user);
            var session = await issuer.IssueNewAsync(user, challenge.Value.Remember, ct);
            await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "login", actorId: user.Id, actorName: user.FullName, ct: ct);
            response.Ok(new LoginResponse { AccessToken = session.AccessToken, AccessTokenExpiresAt = session.AccessTokenExpiresAt, Session = session });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "VerifyTwoFactorHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
