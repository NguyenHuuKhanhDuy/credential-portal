using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Queries.ListRoles;

public record ListRolesQuery : IRequest<BaseResponse<List<RoleListItem>>>;

public class RoleListItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Audience { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Tint { get; set; }
    public bool IsSystem { get; set; }
    public bool IsDefault { get; set; }
    public bool RequiresTwoFactor { get; set; }
    public int MemberCount { get; set; }
    public int PermissionCount { get; set; }
    public int PermissionTotal { get; set; }

    /// <summary>company, department, own or none: the widest data scope the role grants.</summary>
    public string DataScope { get; set; } = "none";
    public DateTime? UpdatedAt { get; set; }
}

public class ListRolesHandler(IUnitOfWork uow, PermissionCatalog catalog, ILogger<ListRolesHandler> logger) : IRequestHandler<ListRolesQuery, BaseResponse<List<RoleListItem>>>
{
    public async Task<BaseResponse<List<RoleListItem>>> Handle(ListRolesQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<RoleListItem>>();
        try
        {
            var members = await uow.UserRoles.GroupBy(x => x.RoleId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            var perms = await uow.RolePermission.GetAll().GroupBy(x => x.RoleId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            var scopeRows = await uow.RolePermission.GetAll().Where(x => x.Scope != null).Select(x => new { x.RoleId, Scope = x.Scope!.Value }).Distinct().ToListAsync(ct);
            var widest = scopeRows.GroupBy(x => x.RoleId).ToDictionary(g => g.Key, g => g.Max(x => x.Scope));
            var total = catalog.AllCodes.Count;
            var roles = await uow.Role.GetAll().AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name).ToListAsync(ct);
            response.Ok(roles.Select(r => new RoleListItem
            {
                Id = r.Id, Name = r.Name!, Description = r.Description, Audience = r.Audience, Mark = r.Mark, Tint = r.Tint, IsSystem = r.IsSystem, IsDefault = r.IsDefault, RequiresTwoFactor = r.RequiresTwoFactor,
                MemberCount = members.GetValueOrDefault(r.Id), PermissionCount = perms.GetValueOrDefault(r.Id), PermissionTotal = total,
                DataScope = widest.TryGetValue(r.Id, out var scopeValue) ? scopeValue switch { PermissionScope.Company => "company", PermissionScope.Department => "department", _ => "own" } : "none",
                UpdatedAt = r.UpdatedAt ?? (r.IsSystem ? null : r.CreatedAt)
            }).ToList());
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListRolesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
