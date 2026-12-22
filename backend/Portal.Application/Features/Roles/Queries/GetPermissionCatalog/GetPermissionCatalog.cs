using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Queries.GetPermissionCatalog;

public record GetPermissionCatalogQuery() : IRequest<BaseResponse<List<PermissionGroupDto>>>;

public record PermissionDto(string Code, string Section, string SectionName, string Title, string Description, bool Sensitive, bool Irreversible, bool SupportsScope);
public record PermissionGroupDto(string Key, string Name, string Description, string? Tag, string? TagLabel, List<PermissionDto> Permissions);

public class GetPermissionCatalogHandler(IUnitOfWork uow, ILogger<GetPermissionCatalogHandler> logger)
    : IRequestHandler<GetPermissionCatalogQuery, BaseResponse<List<PermissionGroupDto>>>
{
    public async Task<BaseResponse<List<PermissionGroupDto>>> Handle(GetPermissionCatalogQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<PermissionGroupDto>>();
        try
        {
            var rows = await uow.Permission.GetAll().AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync(ct);

            var menuTitles = await uow.Menu.GetAll().AsNoTracking().ToDictionaryAsync(m => m.Key, m => m.Title, ct);

            var groups = new List<PermissionGroupDto>();
            var groupRows = await uow.PermissionGroup.GetAll().AsNoTracking().OrderBy(g => g.SortOrder).ToListAsync(ct);
            foreach (var group in groupRows)
            {
                var permissions = rows
                    .Where(p => p.GroupKey == group.Key)
                    .Select(p => new PermissionDto(p.Code, p.MenuKey, menuTitles.TryGetValue(p.MenuKey, out var menuTitle) ? menuTitle.Localize() : p.MenuKey, p.Title.Localize(), p.Description.Localize(), p.Sensitive, p.Irreversible, p.SupportsScope))
                    .ToList();
                groups.Add(new PermissionGroupDto(group.Key, group.Name.Localize(), group.Description.Localize(), group.Tag, group.TagLabel?.Localize() ?? group.Tag, permissions));
            }

            response.Ok(groups);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetPermissionCatalogHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
