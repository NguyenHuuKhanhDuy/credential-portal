using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Portal.Api.Middlewares;
using Portal.Application.Common.Services;
using Portal.Application.Features.Auth.Commands.AcceptInvite;
using Portal.Application.Features.Auth.Commands.ConfirmEmailChange;
using Portal.Application.Features.Auth.Commands.ForgotPassword;
using Portal.Application.Features.Auth.Commands.Login;
using Portal.Application.Features.Auth.Commands.Logout;
using Portal.Application.Features.Auth.Commands.Refresh;
using Portal.Application.Features.Auth.Commands.ResetPassword;
using Portal.Application.Features.Auth.Commands.VerifyTwoFactor;
using Portal.Application.Features.Auth.Queries.GetInvitation;
using Portal.Application.Options;

namespace Portal.Api.Controllers;

[Route("auth")]
[Tags("Auth")]
public class AuthController(IMediator mediator, IOptions<AuthOptions> auth) : ApiControllerBase(mediator)
{
    private readonly AuthOptions _auth = auth.Value;

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope<LoginResponse>>> Login(LoginCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        if (response.Success && response.Data?.Session is { } s)
        {
            SetRefreshCookie(s);
        }
        return response.BuildObjectResult();
    }

    [HttpPost("2fa"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope<LoginResponse>>> VerifyTwoFactor(VerifyTwoFactorCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        if (response.Success && response.Data?.Session is { } s)
        {
            SetRefreshCookie(s);
        }
        return response.BuildObjectResult();
    }

    [HttpPost("refresh"), AllowAnonymous, EnableRateLimiting("auth-refresh"), RequireCsrfHeader]
    public async Task<ActionResult<ApiEnvelope<RefreshResponse>>> Refresh(CancellationToken ct)
    {
        var response = await Mediator.Send(new RefreshCommand(Request.Cookies[_auth.CookieName]), ct);
        if (response.Success && response.Data?.Session is { } s)
        {
            SetRefreshCookie(s);
        }
        else if (!response.Success)
        {
            ClearRefreshCookie();
        }
        return response.BuildObjectResult();
    }

    [HttpPost("logout"), AllowAnonymous, RequireCsrfHeader]
    public async Task<ActionResult<ApiEnvelope>> Logout(CancellationToken ct)
    {
        var response = await Mediator.Send(new LogoutCommand(Request.Cookies[_auth.CookieName]), ct);
        ClearRefreshCookie();
        return response.BuildObjectResult();
    }

    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope>> ForgotPassword(ForgotPasswordCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope>> ResetPassword(ResetPasswordCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        return response.BuildObjectResult();
    }

    /// <summary>The token is sent in the body (not the URL) so it never ends up in access logs.</summary>
    [HttpPost("invitation"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope<InvitationInfoResponse>>> Invitation(GetInvitationQuery query, CancellationToken ct)
    {
        var response = await Mediator.Send(query, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("confirm-email-change"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope>> ConfirmEmailChange(ConfirmEmailChangeCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("accept-invite"), AllowAnonymous, EnableRateLimiting("auth-login")]
    public async Task<ActionResult<ApiEnvelope>> AcceptInvite(AcceptInviteCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        return response.BuildObjectResult();
    }

    private void SetRefreshCookie(IssuedSession s)
    {
        Response.Cookies.Append(_auth.CookieName, s.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = _auth.CrossSite ? SameSiteMode.None : SameSiteMode.Strict,
            Path = _auth.CookiePath,
            Expires = new DateTimeOffset(DateTime.SpecifyKind(s.RefreshTokenExpiresAt, DateTimeKind.Utc)),
        });
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(_auth.CookieName, new CookieOptions { HttpOnly = true, Secure = true, SameSite = _auth.CrossSite ? SameSiteMode.None : SameSiteMode.Strict, Path = _auth.CookiePath });
    }
}
