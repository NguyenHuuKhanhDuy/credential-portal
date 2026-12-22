using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Settings.GetSettings;
using Portal.Application.Features.Settings.UpdateSettings;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/settings")]
[Tags("Settings")]
public class SettingsController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.SettingsView)]
    public async Task<ActionResult<ApiEnvelope<SettingsResponse>>> Get(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetSettingsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("company"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope>> UpdateCompany(UpdateCompanyCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("security"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope>> UpdateSecurity(UpdateSecurityCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("maintenance"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope>> UpdateMaintenance(UpdateMaintenanceCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }
}
