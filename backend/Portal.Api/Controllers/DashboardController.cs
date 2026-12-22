using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.Dashboard.Queries.GetDashboard;

namespace Portal.Api.Controllers;

[Route("api/dashboard")]
[Authorize]
[Tags("Dashboard")]
public class DashboardController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<DashboardResponse>>> Get(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetDashboardQuery(), ct);
        return response.BuildObjectResult();
    }
}
