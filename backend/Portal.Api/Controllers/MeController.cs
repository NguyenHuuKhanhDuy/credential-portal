using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.Auth.Commands.BeginTwoFactorSetup;
using Portal.Application.Features.Auth.Commands.ChangePassword;
using Portal.Application.Features.Auth.Commands.ConfirmTwoFactorSetup;
using Portal.Application.Features.Auth.Commands.DisableTwoFactor;
using Portal.Application.Features.Auth.Commands.RegenerateRecoveryCodes;
using Portal.Application.Features.Auth.Commands.RevokeOtherSessions;
using Portal.Application.Features.Auth.Commands.RevokeSession;
using Portal.Application.Features.Auth.Commands.UpdatePreferences;
using Portal.Application.Features.Auth.Commands.UpdateProfile;
using Portal.Application.Features.Auth.Queries.GetMe;
using Portal.Application.Features.Auth.Queries.GetAdminContact;
using Portal.Application.Features.Auth.Queries.GetMenu;
using Portal.Application.Features.Auth.Queries.GetMyGrants;
using Portal.Application.Features.Auth.Queries.GetSessions;

using Portal.Application.Features.Notifications;

namespace Portal.Api.Controllers;

[Route("me")]
[Authorize]
[Tags("Me")]
public class MeController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<MeResponse>>> Get(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetMeQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("grants")]
    public async Task<ActionResult<ApiEnvelope<MyGrants>>> Grants(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetMyGrantsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("menu")]
    public async Task<ActionResult<ApiEnvelope<List<MenuSectionDto>>>> Menu(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetMenuQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("admin-contact")]
    public async Task<ActionResult<ApiEnvelope<AdminContactDto>>> AdminContact(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetAdminContactQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("profile")]
    public async Task<ActionResult<ApiEnvelope>> UpdateProfile(UpdateProfileCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpGet("notification-preferences")]
    public async Task<ActionResult<ApiEnvelope<List<NotificationPreferenceDto>>>> NotificationPreferences(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetNotificationPreferencesQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("notification-preferences")]
    public async Task<ActionResult<ApiEnvelope>> UpdateNotificationPreferences(UpdateNotificationPreferencesCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("preferences")]
    public async Task<ActionResult<ApiEnvelope>> UpdatePreferences(UpdatePreferencesCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("password")]
    public async Task<ActionResult<ApiEnvelope>> ChangePassword(ChangePasswordCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<ApiEnvelope<List<SessionDto>>>> Sessions(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetSessionsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("sessions/{id:guid}")]
    public async Task<ActionResult<ApiEnvelope>> RevokeSession(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeSessionCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("sessions/revoke-others")]
    public async Task<ActionResult<ApiEnvelope>> RevokeOthers(CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeOtherSessionsCommand(), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("2fa/setup")]
    public async Task<ActionResult<ApiEnvelope<TwoFactorSetupResponse>>> BeginTwoFactor(CancellationToken ct)
    {
        var response = await Mediator.Send(new BeginTwoFactorSetupCommand(), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("2fa/confirm")]
    public async Task<ActionResult<ApiEnvelope<RecoveryCodesResponse>>> ConfirmTwoFactor(ConfirmTwoFactorSetupCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("2fa/recovery-codes")]
    public async Task<ActionResult<ApiEnvelope<RecoveryCodesResponse>>> RegenerateRecoveryCodes(RegenerateRecoveryCodesCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("2fa/disable")]
    public async Task<ActionResult<ApiEnvelope>> DisableTwoFactor(DisableTwoFactorCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }
}
