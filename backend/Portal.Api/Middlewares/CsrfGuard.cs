using BuildingBlocks.Extensions;
using BuildingBlocks.Localization;
using Portal.Domain.Enums;

namespace Portal.Api.Middlewares;

/// <summary>CSRF protection for cookie-based endpoints: require the custom X-Requested-With header. It forces a CORS preflight, which only the frontend origin passes.</summary>
public static class CsrfGuardFilter
{
    public const string HeaderName = "X-Requested-With";
    public const string HeaderValue = "portal-web";

    public static bool IsValid(HttpRequest request)
    {
        return request.Headers.TryGetValue(HeaderName, out var v) && v == "portal-web";
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireCsrfHeaderAttribute : Attribute, Microsoft.AspNetCore.Mvc.Filters.IAuthorizationFilter
{
    /// <summary>In cross-site mode (SameSite=None) the cookie is sent from other origins, so the Origin header must also be one of the configured frontends.</summary>
    private static bool OriginAllowed(HttpContext http)
    {
        var auth = http.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<Portal.Application.Options.AuthOptions>>().Value;
        if (!auth.CrossSite)
        {
            return true;
        }
        var origin = http.Request.Headers.Origin.ToString();
        var allowed = http.RequestServices.GetRequiredService<IConfiguration>().GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return !string.IsNullOrEmpty(origin) && allowed.Contains(origin, StringComparer.OrdinalIgnoreCase);
    }

    public void OnAuthorization(Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext context)
    {
        if (CsrfGuardFilter.IsValid(context.HttpContext.Request) && OriginAllowed(context.HttpContext))
        {
            return;
        }
        var code = ErrorCode.AUTH_CSRF_INVALID;
        context.Result = new Microsoft.AspNetCore.Mvc.ObjectResult(BaseResponseExtension.ErrorEnvelope(code.Localize(), code.Code())) { StatusCode = StatusCodes.Status403Forbidden };
    }
}
