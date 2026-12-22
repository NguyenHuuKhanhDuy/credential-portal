using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Credentials;
using Portal.Application.Features.Credentials.Settings;
using Portal.Application.Features.Credentials.Templates;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/credentials")]
[Tags("Credential setup")]
public class CredentialSetupController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet("options"), Authorize]
    public async Task<ActionResult<ApiEnvelope<CredentialOptionsResponse>>> Options(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetCredentialOptionsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("settings"), RequirePermission(Perms.CredentialSettingsManage)]
    public async Task<ActionResult<ApiEnvelope>> UpdateSettings(CredentialSettings body, [FromQuery] int? version, CancellationToken ct)
    {
        var response = await Mediator.Send(new UpdateCredentialSettingsCommand(body, version), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("templates"), Authorize]
    public async Task<ActionResult<ApiEnvelope<List<TemplateDto>>>> Templates(CancellationToken ct)
    {
        var response = await Mediator.Send(new ListTemplatesQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("templates/{id:guid}"), Authorize]
    public async Task<ActionResult<ApiEnvelope<TemplateDto>>> Template(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetTemplateQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("templates"), RequirePermission(Perms.CredentialTemplatesManage)]
    public async Task<ActionResult<ApiEnvelope<TemplateDto>>> CreateTemplate(TemplateBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new SaveTemplateCommand(null, body), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("templates/{id:guid}"), RequirePermission(Perms.CredentialTemplatesManage)]
    public async Task<ActionResult<ApiEnvelope<TemplateDto>>> UpdateTemplate(Guid id, TemplateBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new SaveTemplateCommand(id, body), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("templates/{id:guid}"), RequirePermission(Perms.CredentialTemplatesManage)]
    public async Task<ActionResult<ApiEnvelope>> DeleteTemplate(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new DeleteTemplateCommand(id), ct);
        return response.BuildObjectResult();
    }
}
