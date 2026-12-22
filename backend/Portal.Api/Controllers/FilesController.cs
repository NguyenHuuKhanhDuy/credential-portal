using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Application.Common.Files;
using Portal.Application.Features.Files.Queries.GetStoredFile;

namespace Portal.Api.Controllers;

/// <summary>
/// Serves uploaded images from whichever provider holds them. Anonymous because an &lt;img&gt; cannot send a token (and the
/// logo is on the sign-in page); the names are random and cannot be listed.
/// </summary>
[ApiController]
[Route("files")]
[ApiExplorerSettings(IgnoreApi = true)]
public class FilesController(IMediator mediator) : ControllerBase
{
    [HttpGet("{folder}/{name}"), AllowAnonymous]
    public async Task<IActionResult> Get(string folder, string name, CancellationToken ct)
    {
        var key = $"{folder}/{name}";
        var response = await mediator.Send(new GetStoredFileQuery(key), ct);
        if (!response.Success || response.Data is null)
        {
            return StatusCode((int)response.StatusCode);
        }

        // A new upload gets a new name, so a browser may keep this one for good.
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(response.Data.Content, FileKeys.ContentType(key));
    }
}
