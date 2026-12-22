using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetMyGrants;

/// <summary>What the signed-in person may hand out. The screens use it to block choices the server would refuse.</summary>
public record GetMyGrantsQuery : IRequest<BaseResponse<MyGrants>>;

public record GrantablePermission(string Code, string? MaxScope);

public class MyGrants
{
    public bool IsAdministrator { get; set; }
    public List<Guid> AssignableRoleIds { get; set; } = [];

    /// <summary>The permissions this person holds, each with the widest data scope they may give.</summary>
    public List<GrantablePermission> Permissions { get; set; } = [];

    /// <summary>True when the person may only place others in their own department.</summary>
    public bool DepartmentLimited { get; set; }
    public Guid? DepartmentId { get; set; }
}

public class GetMyGrantsHandler(ICurrentUser current, IPermissionService permissions, PermissionCatalog catalog, AdminGuard admins, GrantGuard grant, ILogger<GetMyGrantsHandler> logger)
    : IRequestHandler<GetMyGrantsQuery, BaseResponse<MyGrants>>
{
    public async Task<BaseResponse<MyGrants>> Handle(GetMyGrantsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<MyGrants>();
        try
        {
            if (current.UserId is not { } me)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var isAdministrator = await admins.IsAdminAsync(me, ct);
            var mine = await permissions.GetAsync(me, ct);
            var limit = await grant.DepartmentLimitAsync(ct);
            var assignable = await grant.AssignableRoleIdsAsync(ct);

            var held = new List<GrantablePermission>();
            foreach (var code in mine.Codes.OrderBy(c => c))
            {
                var definition = catalog.Find(code);
                if (definition is null)
                {
                    continue;
                }

                string? maxScope = null;
                if (definition.SupportsScope)
                {
                    var scope = mine.Scopes.TryGetValue(code, out var s) ? s : PermissionScope.Own;
                    maxScope = scope.ToString().ToLowerInvariant();
                }

                held.Add(new GrantablePermission(code, maxScope));
            }

            response.Ok(new MyGrants
            {
                IsAdministrator = isAdministrator,
                AssignableRoleIds = assignable.ToList(),
                Permissions = held,
                DepartmentLimited = !isAdministrator && limit.Limited,
                DepartmentId = limit.OwnDepartmentId,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetMyGrantsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
