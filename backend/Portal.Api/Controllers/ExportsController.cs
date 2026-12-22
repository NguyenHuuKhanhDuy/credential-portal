using BuildingBlocks.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.Exports.Queries.DownloadExport;

namespace Portal.Api.Controllers;

[Route("api/exports")]
[Authorize]
[Tags("Exports")]
public class ExportsController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(FileContentResult), 200, "text/csv")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var res = await Mediator.Send(new DownloadExportQuery(id), ct);
        if (res.Success && res.Data is not null)
        {
            return this.ToCsv(res.Data);
        }
        return res.BuildObjectResult();
    }
}
