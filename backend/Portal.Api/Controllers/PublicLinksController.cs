using System.Globalization;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Features.Credentials;
using Portal.Application.Features.Credentials.Public;

namespace Portal.Api.Controllers;

/// <summary>
/// What a partner's browser calls, without signing in. The link token and the visit token travel in headers, never in
/// the address, so they do not reach access logs.
/// </summary>
[Route("api/public/links")]
[Tags("Public links")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicLinksController(IMediator mediator) : ApiControllerBase(mediator)
{
    public const string TokenHeader = "X-Link-Token";
    public const string SessionHeader = "X-Link-Session";

    [HttpPost("open")]
    public async Task<ActionResult<ApiEnvelope<PublicLink>>> Open([FromHeader(Name = TokenHeader)] string? token, CancellationToken ct)
    {
        var response = await Mediator.Send(new OpenLinkCommand(token), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("code")]
    public async Task<ActionResult<ApiEnvelope<CodeSent>>> SendCode([FromHeader(Name = TokenHeader)] string? token, CancellationToken ct)
    {
        var response = await Mediator.Send(new SendCodeCommand(token, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("verify")]
    public async Task<ActionResult<ApiEnvelope<VerifyResult>>> Verify([FromHeader(Name = TokenHeader)] string? token, VerifyBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new VerifyCodeCommand(token, body.Code), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("submit"), RequestSizeLimit(80_000_000)]
    public async Task<ActionResult<ApiEnvelope<SubmitReceipt>>> Submit(
        [FromHeader(Name = TokenHeader)] string? token, [FromHeader(Name = SessionHeader)] string? session, SubmitBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new SubmitValuesCommand(token, session, body.Values), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("files/{fieldId:guid}")]
    public async Task<ActionResult<ApiEnvelope<PublicFile>>> File(
        [FromHeader(Name = TokenHeader)] string? token, [FromHeader(Name = SessionHeader)] string? session, Guid fieldId, CancellationToken ct)
    {
        var response = await Mediator.Send(new DownloadSharedFileCommand(token, session, fieldId), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("leave")]
    public async Task<ActionResult<ApiEnvelope>> Leave(
        [FromHeader(Name = TokenHeader)] string? token, [FromHeader(Name = SessionHeader)] string? session, CancellationToken ct)
    {
        var response = await Mediator.Send(new LeaveLinkCommand(token, session), ct);
        return response.BuildObjectResult();
    }
}

public class VerifyBody
{
    public string? Code { get; set; }
}

public class SubmitBody
{
    public List<FieldInput> Values { get; set; } = [];
}
