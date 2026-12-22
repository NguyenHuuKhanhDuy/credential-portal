using System.Security.Claims;
using BuildingBlocks.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Permissions;
using Portal.Domain.Enums;
using BuildingBlocks.Localization;

namespace Portal.Api.Authorization;

public class PermissionRequirement(string code) : IAuthorizationRequirement
{
    public string Code { get; } = code;
}

public class PermissionPolicyProvider(IOptions<AuthorizationOptions> options, PermissionCatalog catalog) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PermissionPolicy.Prefix, StringComparison.Ordinal))
        {
            return await base.GetPolicyAsync(policyName);
        }
        var code = policyName[PermissionPolicy.Prefix.Length..];
        // A misspelled permission code is a programming error: fail instead of letting the request through.
        if (!catalog.Contains(code))
        {
            throw new InvalidOperationException($"[RequirePermission] uses undeclared permission '{code}'.");
        }
        return new AuthorizationPolicyBuilder().RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(code)).Build();
    }
}

public class PermissionAuthorizationHandler(IPermissionService permissions) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        // A staff-scoped token (2FA overdue or no admin permissions) never passes a permission requirement.
        if (context.User.HasClaim(ApplicationConstant.Claims.Scope, ApplicationConstant.Claims.ScopeStaff))
        {
            return;
        }
        var sub = context.User.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
        {
            return;
        }
        if (await permissions.HasAsync(userId, requirement.Code))
        {
            context.Succeed(requirement);
        }
    }
}

public class EnvelopeAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
    {
        if (result.Challenged || result.Forbidden)
        {
            var code = result.Challenged ? ErrorCode.UNAUTHORIZED : ErrorCode.FORBIDDEN;
            context.Response.StatusCode = result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(BaseResponseExtension.ErrorEnvelope(code.Localize(), code.Code()));
            return;
        }
        await _default.HandleAsync(next, context, policy, result);
    }
}
