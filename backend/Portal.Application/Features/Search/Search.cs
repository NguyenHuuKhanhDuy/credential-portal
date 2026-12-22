using System.Globalization;
using System.Text;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Enums;
using Portal.Domain.Localization;

namespace Portal.Application.Features.Search;

public record SearchQuery(string Q) : IRequest<BaseResponse<SearchResponse>>;

public class SearchItem
{
    public string? Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Meta { get; set; }
    public string Path { get; set; } = string.Empty;
}

public class SearchGroup
{
    /// <summary>users, roles, departments, pages or actions.</summary>
    public string Kind { get; set; } = string.Empty;

    public List<SearchItem> Items { get; set; } = [];
}

public class SearchResponse
{
    public List<SearchGroup> Groups { get; set; } = [];
}

public class SearchHandler(IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, UserScope scope, ILogger<SearchHandler> logger) : IRequestHandler<SearchQuery, BaseResponse<SearchResponse>>
{
    public const int PerGroup = 5;

    public async Task<BaseResponse<SearchResponse>> Handle(SearchQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<SearchResponse>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var text = (request.Q ?? string.Empty).Trim();
            var result = new SearchResponse();
            if (text.Length == 0)
            {
                response.Ok(result);
                return response;
            }
            if (text.Length > 100)
            {
                text = text[..100];
            }

            var effective = await permissions.GetAsync(uid, ct);
            var lower = text.ToLowerInvariant();

            if (effective.Codes.Contains(Perms.UsersView))
            {
                var query = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking().Where(u => u.Status != UserStatus.Pending || u.Email != null), Perms.UsersView, ct);
                var users = await query
                    .Where(u => u.FullName.ToLower().Contains(lower) || u.Email!.ToLower().Contains(lower))
                    .OrderBy(u => u.FullName)
                    .Take(PerGroup)
                    .Select(u => new { u.Id, u.FullName, u.Email, Department = u.Department != null ? u.Department.Name : null })
                    .ToListAsync(ct);
                AddGroup(result, "users", users.Select(u => new SearchItem
                {
                    Id = u.Id.ToString(),
                    Label = u.FullName,
                    Meta = u.Department is null ? u.Email : $"{u.Email} · {u.Department}",
                    Path = $"/admin/users/{u.Id}",
                }));
            }

            if (effective.Codes.Contains(Perms.RolesView))
            {
                var roles = await uow.Role.GetAll().AsNoTracking()
                    .Where(r => r.Name!.ToLower().Contains(lower))
                    .OrderBy(r => r.Name)
                    .Take(PerGroup)
                    .Select(r => new { r.Id, r.Name })
                    .ToListAsync(ct);
                AddGroup(result, "roles", roles.Select(r => new SearchItem { Id = r.Id.ToString(), Label = r.Name ?? string.Empty, Path = $"/admin/roles/{r.Id}" }));
            }

            if (effective.Codes.Contains(Perms.DepartmentsView))
            {
                var departments = await uow.Department.GetAll().AsNoTracking()
                    .Where(d => d.Name.ToLower().Contains(lower) || d.Code.ToLower().Contains(lower))
                    .OrderBy(d => d.Name)
                    .Take(PerGroup)
                    .Select(d => new { d.Id, d.Name, d.Code })
                    .ToListAsync(ct);
                AddGroup(result, "departments", departments.Select(d => new SearchItem { Id = d.Id.ToString(), Label = d.Name, Meta = d.Code, Path = $"/admin/departments/{d.Id}" }));
            }

            var needle = Fold(text);
            var pages = new List<SearchItem>();
            var menus = await uow.Menu.GetAll().AsNoTracking().Where(m => m.IsActive && m.Path != null).OrderBy(m => m.ParentId != null).ThenBy(m => m.SortOrder).ToListAsync(ct);
            var menuTitles = menus.ToDictionary(m => m.Id, m => m.Title);
            foreach (var menu in menus)
            {
                if (menu.PermissionCode is not null && !effective.Codes.Contains(menu.PermissionCode))
                {
                    continue;
                }
                var title = menu.Title.Localize();
                if (Fold(title).Contains(needle))
                {
                    string? parentTitle = null;
                    if (menu.ParentId is { } parentId && menuTitles.TryGetValue(parentId, out var parent))
                    {
                        parentTitle = parent.Localize();
                    }
                    pages.Add(new SearchItem { Label = title, Meta = parentTitle, Path = menu.Path! });
                }
            }
            AddGroup(result, "pages", pages.Take(PerGroup));

            var actions = new List<SearchItem>();
            var actionRows = await uow.SearchAction.GetAll().AsNoTracking().OrderBy(a => a.SortOrder).ToListAsync(ct);
            foreach (var action in actionRows)
            {
                if (action.PermissionCode is not null && !effective.Codes.Contains(action.PermissionCode))
                {
                    continue;
                }
                var title = action.Title.Localize();
                if (Fold(title).Contains(needle))
                {
                    actions.Add(new SearchItem { Label = title, Path = action.Path });
                }
            }
            AddGroup(result, "actions", actions.Take(PerGroup));

            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SearchHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private static void AddGroup(SearchResponse result, string kind, IEnumerable<SearchItem> items)
    {
        var list = items.ToList();
        if (list.Count == 0)
        {
            return;
        }
        result.Groups.Add(new SearchGroup { Kind = kind, Items = list });
    }

    /// <summary>Lower case without accents, so "bao tri" finds "Bảo trì".</summary>
    private static string Fold(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch == 'đ' || ch == 'Đ' ? 'd' : char.ToLowerInvariant(ch));
            }
        }
        return builder.ToString();
    }
}
