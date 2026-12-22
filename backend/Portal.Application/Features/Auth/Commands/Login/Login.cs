using System.Text.Json.Serialization;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Settings;
using Portal.Domain.Enums;
using Portal.Domain.Entities;

namespace Portal.Application.Features.Auth.Commands.Login;

public record LoginCommand(string Email, string Password, bool Remember) : IRequest<BaseResponse<LoginResponse>>;

public class LoginResponse
{
    public bool RequiresTwoFactor { get; set; }
    public string? ChallengeToken { get; set; }
    public string? AccessToken { get; set; }
    public DateTime? AccessTokenExpiresAt { get; set; }
    public int? RetryAfterSeconds { get; set; }
    /// <summary>Only used by the controller to set the cookie; never serialized to JSON.</summary>
    [JsonIgnore] public IssuedSession? Session { get; set; }
}

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).EmailField();
        RuleFor(x => x.Password).RequiredField().MaximumLength(128).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class LoginHandler(UserManager<AppUser> users, SessionIssuer issuer, IJwtTokenService jwt, ISettingsService settings, AdminGuard guard, IAuditWriter audit, ILogger<LoginHandler> logger, TimeProvider time)
    : IRequestHandler<LoginCommand, BaseResponse<LoginResponse>>
{
    public async Task<BaseResponse<LoginResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<LoginResponse>();
        const string fn = "LoginHandler.Handle";
        try
        {
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null)
            {
                response.Unauthorized(ErrorCode.AUTH_INVALID_CREDENTIALS);
                return response;
            }

            if (await users.IsLockedOutAsync(user))
            {
                var seconds = Math.Max(1, (int)Math.Ceiling(LockoutTiming.Remaining(user.LockoutEnd, time).TotalSeconds));
                response.Locked(ErrorCode.AUTH_TEMP_LOCKED);
                response.Data = new LoginResponse { RetryAfterSeconds = seconds };
                return response;
            }

            if (!await users.CheckPasswordAsync(user, request.Password))
            {
                await users.AccessFailedAsync(user);
                await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "login_failed", actorId: user.Id, actorName: user.FullName, ct: ct);
                if (await users.IsLockedOutAsync(user))
                {
                    response.Locked(ErrorCode.AUTH_TEMP_LOCKED);
                    response.Data = new LoginResponse { RetryAfterSeconds = (int)LockoutTiming.Remaining(user.LockoutEnd, time).TotalSeconds };
                    return response;
                }
                response.Unauthorized(ErrorCode.AUTH_INVALID_CREDENTIALS);
                return response;
            }

            // Password is correct: only now reveal the account state (avoids user enumeration).
            if (user.Status == UserStatus.Locked)
            {
                response.Locked(ErrorCode.AUTH_ACCOUNT_LOCKED);
                return response;
            }
            if (user.Status == UserStatus.Pending)
            {
                response.Forbidden(ErrorCode.AUTH_ACCOUNT_PENDING);
                return response;
            }

            var maintenance = await settings.GetAsync<MaintenanceSettings>(SettingsKeys.Maintenance, ct);
            if (MaintenanceRules.IsActive(maintenance, time.GetUtcNow().UtcDateTime) && !(maintenance.ExemptSystemRoles && await guard.IsAdminAsync(user.Id, ct)))
            {
                response.ServiceUnavailable(ErrorCode.MAINTENANCE);
                return response;
            }

            await users.ResetAccessFailedCountAsync(user);

            if (user.TwoFactorEnabled)
            {
                response.Ok(new LoginResponse { RequiresTwoFactor = true, ChallengeToken = jwt.CreateTwoFactorChallenge(user.Id, request.Remember) });
                return response;
            }

            var session = await issuer.IssueNewAsync(user, request.Remember, ct);
            await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "login", actorId: user.Id, actorName: user.FullName, ct: ct);
            response.Ok(new LoginResponse { AccessToken = session.AccessToken, AccessTokenExpiresAt = session.AccessTokenExpiresAt, Session = session });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, fn);
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
