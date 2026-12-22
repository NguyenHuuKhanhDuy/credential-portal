using System.Security.Claims;
using BuildingBlocks.Contexts;
using Microsoft.AspNetCore.Http;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;

namespace Portal.Infrastructure.Services;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue("sub") ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public string DisplayName => Principal?.FindFirstValue("name") ?? (UserId?.ToString() ?? "system");
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
    public string? TraceId => TraceContext.TraceId;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public Guid? SessionId => Guid.TryParse(Principal?.FindFirstValue(ApplicationConstant.Claims.SessionId), out var id) ? id : null;
    public int? PermVersionInToken => int.TryParse(Principal?.FindFirstValue(ApplicationConstant.Claims.PermVersion), out var v) ? v : null;
}
