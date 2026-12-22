using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.EmailTemplates;
using Portal.Application.Features.EmailTemplates.Commands.RestoreEmailTemplate;
using Portal.Application.Features.EmailTemplates.Commands.SendTestEmailTemplate;
using Portal.Application.Features.EmailTemplates.Commands.UpdateEmailTemplate;
using Portal.Application.Features.EmailTemplates.Queries.GetEmailTemplate;
using Portal.Application.Features.EmailTemplates.Queries.ListEmailTemplates;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/email-templates")]
[Tags("EmailTemplates")]
public class EmailTemplatesController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.SettingsView)]
    public async Task<ActionResult<ApiEnvelope<List<EmailTemplateListItem>>>> List(CancellationToken ct)
    {
        var response = await Mediator.Send(new ListEmailTemplatesQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{key}"), RequirePermission(Perms.SettingsView)]
    public async Task<ActionResult<ApiEnvelope<EmailTemplateDetail>>> Get(string key, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetEmailTemplateQuery(key), ct);
        return response.BuildObjectResult();
    }

    [HttpPut("{key}/{language}"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope<List<EmailTemplateIssue>>>> Update(string key, string language, EmailTemplateText body, [FromQuery] int? version, CancellationToken ct)
    {
        var response = await Mediator.Send(new UpdateEmailTemplateCommand(key, language, body, version), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{key}/restore"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope>> Restore(string key, RestoreBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new RestoreEmailTemplateCommand(key, body.Languages, body.Version), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{key}/{language}/test"), RequirePermission(Perms.SettingsManage)]
    public async Task<ActionResult<ApiEnvelope<SendTestEmailTemplateResponse>>> SendTest(string key, string language, EmailTemplateText body, CancellationToken ct)
    {
        var response = await Mediator.Send(new SendTestEmailTemplateCommand(key, language, body), ct);
        return response.BuildObjectResult();
    }

    public record RestoreBody(List<string> Languages, int? Version = null);
}
