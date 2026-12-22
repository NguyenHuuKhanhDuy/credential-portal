using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.Notifications;
using Portal.Application.Features.Search;

namespace Portal.Api.Controllers;

[Route("api/notifications")]
[Authorize]
[Tags("Notifications")]
public class NotificationsController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<NotificationListResponse>>> List([FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] bool unread = false, CancellationToken ct = default)
    {
        var response = await Mediator.Send(new ListNotificationsQuery(page, limit, unread), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiEnvelope>> Read(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new MarkNotificationReadCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiEnvelope>> ReadAll(CancellationToken ct)
    {
        var response = await Mediator.Send(new MarkAllNotificationsReadCommand(), ct);
        return response.BuildObjectResult();
    }
}

[Route("api/search")]
[Authorize]
[Tags("Search")]
public class SearchController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    public async Task<ActionResult<ApiEnvelope<SearchResponse>>> Search([FromQuery] string q = "", CancellationToken ct = default)
    {
        var response = await Mediator.Send(new SearchQuery(q), ct);
        return response.BuildObjectResult();
    }
}
