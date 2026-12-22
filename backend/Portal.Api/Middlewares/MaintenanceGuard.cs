using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Features.Settings;

namespace Portal.Api.Middlewares;

/// <summary>
/// During a maintenance window signed-in users without an exempt role get 503 MAINTENANCE, which the app turns into the maintenance page.
/// Anonymous calls pass (the login handler makes the same decision) so the status endpoint and sign-in keep working.
/// </summary>
public class MaintenanceGuard(RequestDelegate next, TimeProvider time)
{
    private static readonly string[] OpenPaths = ["/system", "/files", "/health", "/auth/logout", "/swagger", "/openapi"];

    public async Task InvokeAsync(HttpContext http, ISettingsService settings)
    {
        if (http.User.Identity?.IsAuthenticated != true || IsOpen(http.Request.Path))
        {
            await next(http);
            return;
        }

        var maintenance = await settings.GetAsync<MaintenanceSettings>(SettingsKeys.Maintenance, http.RequestAborted);
        var active = MaintenanceRules.IsActive(maintenance, time.GetUtcNow().UtcDateTime);
        var exempt = maintenance.ExemptSystemRoles && http.User.IsInRole(ApplicationConstant.Roles.Administrator);
        if (!active || exempt)
        {
            await next(http);
            return;
        }

        http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await http.Response.WriteAsJsonAsync(new { success = false, errorMessageCode = "MAINTENANCE", traceId = http.TraceIdentifier });
    }

    private static bool IsOpen(PathString path)
    {
        return OpenPaths.Any(p => path.StartsWithSegments(p));
    }
}
