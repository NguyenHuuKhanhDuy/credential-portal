using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetMenu;

public record GetMenuQuery() : IRequest<BaseResponse<List<MenuSectionDto>>>;

public class MenuItemDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Path { get; set; }
    public List<MenuItemDto> Children { get; set; } = [];
}

public class MenuSectionDto
{
    public string? SectionKey { get; set; }
    public List<MenuItemDto> Items { get; set; } = [];
}

public class GetMenuHandler(IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, ILogger<GetMenuHandler> logger)
    : IRequestHandler<GetMenuQuery, BaseResponse<List<MenuSectionDto>>>
{
    public async Task<BaseResponse<List<MenuSectionDto>>> Handle(GetMenuQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<MenuSectionDto>>();
        try
        {
            if (current.UserId is not { } userId)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var effective = await permissions.GetAsync(userId, ct);
            var rows = await uow.Menu.GetAll().AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.SortOrder).ToListAsync(ct);
            var visible = rows.Where(m => m.Path is not null).Where(m => m.PermissionCode is null || effective.Codes.Contains(m.PermissionCode)).ToList();

            var items = visible.ToDictionary(m => m.Id, m => new MenuItemDto
            {
                Key = m.Key,
                Title = m.Title.Localize(),
                Icon = m.Icon,
                Path = m.Path,
            });

            var sections = new List<MenuSectionDto>();
            foreach (var row in visible)
            {
                if (row.ParentId is { } parentId && items.TryGetValue(parentId, out var parent))
                {
                    parent.Children.Add(items[row.Id]);
                    continue;
                }

                var section = sections.FirstOrDefault(s => s.SectionKey == row.SectionKey);
                if (section is null)
                {
                    section = new MenuSectionDto { SectionKey = row.SectionKey };
                    sections.Add(section);
                }
                section.Items.Add(items[row.Id]);
            }

            // A menu that only groups others (no permission of its own) is left out when none of them is visible.
            var grouping = rows.Where(m => m.PermissionCode is null && rows.Any(c => c.ParentId == m.Id)).Select(m => m.Key).ToHashSet();
            foreach (var section in sections)
            {
                section.Items.RemoveAll(i => grouping.Contains(i.Key) && i.Children.Count == 0);
            }
            sections.RemoveAll(s => s.Items.Count == 0);

            response.Ok(sections);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetMenuHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
