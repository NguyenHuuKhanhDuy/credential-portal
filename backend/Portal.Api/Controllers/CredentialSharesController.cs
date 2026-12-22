using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Credentials.Links;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Api.Controllers;

[Route("api/credentials/shares")]
[Tags("Credential shares")]
public class CredentialSharesController(IMediator mediator) : ApiControllerBase(mediator)
{
    private const CredentialLinkKind Kind = CredentialLinkKind.Share;

    [HttpGet, RequirePermission(Perms.CredentialSharesView)]
    public async Task<ActionResult<ApiPagedEnvelope<LinkListItem>>> List(
        [FromQuery] string? filter, [FromQuery] string? search, [FromQuery] Guid? creatorId, [FromQuery] int page = 1, [FromQuery] int limit = 20, CancellationToken ct = default)
    {
        var response = await Mediator.Send(new ListLinksQuery(Kind, filter, search, creatorId, page, limit), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("counts"), RequirePermission(Perms.CredentialSharesView)]
    public async Task<ActionResult<ApiEnvelope<LinkCounts>>> Counts(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetLinkCountsQuery(Kind), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}"), RequirePermission(Perms.CredentialSharesView)]
    public async Task<ActionResult<ApiEnvelope<LinkDetail>>> Get(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetLinkQuery(Kind, id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost, RequirePermission(Perms.CredentialSharesView), RequestSizeLimit(80_000_000)]
    public async Task<ActionResult<ApiEnvelope<CreatedLink>>> Create(CreateLinkBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new CreateLinkCommand(Kind, body), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/address"), RequirePermission(Perms.CredentialSharesView)]
    public async Task<ActionResult<ApiEnvelope<CreatedLink>>> Address(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetLinkAddressQuery(Kind, id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/extend"), RequirePermission(Perms.CredentialSharesManage)]
    public async Task<ActionResult<ApiEnvelope>> Extend(Guid id, ExtendBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new ExtendLinkCommand(Kind, id, body.ExpiresAt), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/revoke"), RequirePermission(Perms.CredentialSharesManage)]
    public async Task<ActionResult<ApiEnvelope>> Revoke(Guid id, ReasonBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeLinkCommand(Kind, id, body.Reason), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/unlock"), RequirePermission(Perms.CredentialSharesManage)]
    public async Task<ActionResult<ApiEnvelope>> Unlock(Guid id, ReasonBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new UnlockLinkCommand(Kind, id, body.Reason), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/passcode"), RequirePermission(Perms.CredentialSharesManage)]
    public async Task<ActionResult<ApiEnvelope<CreatedLink>>> NewPasscode(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new NewPasscodeCommand(Kind, id), ct);
        return response.BuildObjectResult();
    }

    /// <summary>A secret value needs the reveal permission and a fresh two-factor code; the handler checks both.</summary>
    [HttpPost("{id:guid}/fields/{fieldId:guid}/reveal"), RequirePermission(Perms.CredentialSharesView)]
    public async Task<ActionResult<ApiEnvelope<RevealedValue>>> Reveal(Guid id, Guid fieldId, RevealBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevealValueCommand(Kind, id, fieldId, body.Code, body.Copy), ct);
        return response.BuildObjectResult();
    }
}
