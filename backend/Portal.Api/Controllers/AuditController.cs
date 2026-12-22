using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Audit.Queries.ExportAuditLogs;
using Portal.Application.Features.Audit.Queries.GetAuditLog;
using Portal.Application.Features.Audit.Queries.ListAuditActors;
using Portal.Application.Features.Audit.Queries.ListAuditLogs;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/audit-logs")]
[Tags("Audit")]
public class AuditController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.AuditView)]
    public async Task<ActionResult<ApiPagedEnvelope<AuditLogDto>>> List([FromQuery] ListAuditLogsQuery q, CancellationToken ct)
    {
        var response = await Mediator.Send(q, ct);
        return response.BuildObjectResult();
    }

    [HttpGet("actors"), RequirePermission(Perms.AuditView)]
    public async Task<ActionResult<ApiEnvelope<List<AuditActorDto>>>> Actors(CancellationToken ct)
    {
        var response = await Mediator.Send(new ListAuditActorsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}"), RequirePermission(Perms.AuditView)]
    public async Task<ActionResult<ApiEnvelope<AuditLogDetail>>> Get(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetAuditLogQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("export"), RequirePermission(Perms.AuditExport)]
    [ProducesResponseType(typeof(FileContentResult), 200, "text/csv")]
    public async Task<IActionResult> Export([FromQuery] ExportAuditLogsQuery q, CancellationToken ct)
    {
        var res = await Mediator.Send(q, ct);
        if (res.Success && res.Data?.File is not null)
        {
            return this.ToCsv(res.Data.File);
        }
        return res.BuildObjectResult();
    }
}
