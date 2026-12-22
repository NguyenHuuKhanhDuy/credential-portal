using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.System.Queries.GetSystemStatus;

namespace Portal.Api.Controllers;

[Route("system")]
public class SystemController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet("status"), AllowAnonymous]
    public async Task<ActionResult<ApiEnvelope<SystemStatusResponse>>> Status(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetSystemStatusQuery(), ct);
        return response.BuildObjectResult();
    }
}
