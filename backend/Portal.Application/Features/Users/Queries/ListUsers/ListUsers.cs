using Portal.Application.Common.Extensions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.ListUsers;

/// <summary>The filters of the list popover. LastActive is one of "week", "stale30" or "never".</summary>
public record UserFilterExtra(List<Guid>? RoleIds = null, bool IncludeChildDepartments = false, bool? TwoFactor = null, string? LastActive = null);

public record ListUsersQuery(string? Search, UserStatus? Status, Guid? RoleId, Guid? DepartmentId, string? Sort, List<Guid>? RoleIds = null, bool? IncludeChildDepartments = null, bool? TwoFactor = null, string? LastActive = null) : PagingRequest, IRequest<BasePagingResponse<UserListItem>>
{
    public UserFilterExtra Extra()
    {
        return new UserFilterExtra(RoleIds, IncludeChildDepartments == true, TwoFactor, LastActive);
    }
}

public class UserListItem
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Department { get; set; }
    public UserStatus Status { get; set; }
    public List<RoleChip> Roles { get; set; } = [];
    public DateTime? LastActiveAt { get; set; }
    public bool TwoFactorEnabled { get; set; }

    /// <summary>When the open invitation of a pending person stops working.</summary>
    public DateTime? InviteExpiresAt { get; set; }

    /// <summary>False when this person holds something the caller does not; only name, phone and job title can then be edited.</summary>
    public bool CanManage { get; set; } = true;
}

public record RoleChip(Guid Id, string Name, int Tint);

public class ListUsersHandler(IUnitOfWork uow, UserScope scope, ILogger<ListUsersHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<ListUsersQuery, BasePagingResponse<UserListItem>>
{
    /// <summary>Looks up what the filter needs from the database (the path of the chosen department) before the query is built.</summary>
    public static async Task<string?> DepartmentPathAsync(IUnitOfWork uow, Guid? departmentId, UserFilterExtra? extra, CancellationToken ct)
    {
        if (departmentId is null || extra is not { IncludeChildDepartments: true })
        {
            return null;
        }
        return await uow.Department.GetAll().Where(d => d.Id == departmentId).Select(d => d.Path).FirstOrDefaultAsync(ct);
    }

    public static IQueryable<AppUser> Filter(IQueryable<AppUser> q, string? search, UserStatus? status, Guid? roleId, Guid? departmentId, IQueryable<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>> userRoles, DateTime now, UserFilterExtra? extra = null, string? departmentPath = null)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(u => u.FullName.ToLower().Contains(s) || u.Email!.ToLower().Contains(s));
        }
        if (status is not null)
        {
            q = q.Where(u => u.Status == status);
        }
        if (departmentPath is not null)
        {
            q = q.Where(u => u.Department != null && u.Department.Path.StartsWith(departmentPath));
        }
        else if (departmentId is not null)
        {
            q = q.Where(u => u.DepartmentId == departmentId);
        }
        if (roleId is not null)
        {
            q = q.Where(u => userRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }
        if (extra is null)
        {
            return q;
        }
        if (extra.RoleIds is { Count: > 0 })
        {
            var roleIds = extra.RoleIds;
            q = q.Where(u => userRoles.Any(ur => ur.UserId == u.Id && roleIds.Contains(ur.RoleId)));
        }
        if (extra.TwoFactor is not null)
        {
            var wanted = extra.TwoFactor.Value;
            q = q.Where(u => u.TwoFactorEnabled == wanted);
        }
        if (extra.LastActive == "week")
        {
            var since = now.AddDays(-7);
            q = q.Where(u => u.LastActiveAt != null && u.LastActiveAt >= since);
        }
        else if (extra.LastActive == "stale30")
        {
            var before = now.AddDays(-30);
            q = q.Where(u => u.LastActiveAt != null && u.LastActiveAt < before);
        }
        else if (extra.LastActive == "never")
        {
            q = q.Where(u => u.LastActiveAt == null);
        }
        return q;
    }

    public static IOrderedQueryable<AppUser> Sort(IQueryable<AppUser> q, string? sort)
    {
        return sort switch
        {
            "name" => q.OrderBy(u => u.FullName),
            "-name" => q.OrderByDescending(u => u.FullName),
            "email" => q.OrderBy(u => u.Email),
            "-active" => q.OrderByDescending(u => u.LastActiveAt),
            "active" => q.OrderBy(u => u.LastActiveAt),
            "-created" => q.OrderByDescending(u => u.CreatedAt),
            _ => q.OrderBy(u => u.FullName),
        };
    }

    public async Task<BasePagingResponse<UserListItem>> Handle(ListUsersQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<UserListItem>();
        try
        {
            var q = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            var extra = request.Extra();
            var path = await DepartmentPathAsync(uow, request.DepartmentId, extra, ct);
            q = Filter(q, request.Search, request.Status, request.RoleId, request.DepartmentId, uow.UserRoles, time.GetUtcNow().UtcDateTime, extra, path);
            var page = await Sort(q, request.Sort).ThenBy(u => u.Id)
                .Select(u => new { u.Id, u.Email, u.FullName, u.JobTitle, u.DepartmentId, Department = u.Department != null ? u.Department.Name : null, u.Status, u.LastActiveAt, u.TwoFactorEnabled })
                .ToListAsPageAsync(request.Page, request.Limit, ct);
            var rows = page.Data;
            var ids = rows.Select(r => r.Id).ToList();
            var roles = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ids.Contains(ur.UserId) select new { ur.UserId, Chip = new RoleChip(r.Id, r.Name!, r.Tint) }).ToListAsync(ct);
            var byUser = roles.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Chip).ToList());

            var pendingIds = rows.Where(r => r.Status == UserStatus.Pending).Select(r => r.Id).ToList();
            var expiries = await uow.Invitation.GetAll().Where(i => pendingIds.Contains(i.UserId) && i.UsedAt == null && i.SupersededAt == null)
                .GroupBy(i => i.UserId).Select(g => new { UserId = g.Key, ExpiresAt = g.Max(i => i.ExpiresAt) }).ToListAsync(ct);
            var expiryByUser = expiries.ToDictionary(x => x.UserId, x => x.ExpiresAt);

            var manageable = await grant.ManageableUserIdsAsync(ids, ct);

            response.Ok(rows.Select(r => new UserListItem
            {
                Id = r.Id, Email = r.Email!, FullName = r.FullName, JobTitle = r.JobTitle, DepartmentId = r.DepartmentId, Department = r.Department,
                Status = r.Status, LastActiveAt = r.LastActiveAt, TwoFactorEnabled = r.TwoFactorEnabled, Roles = byUser.GetValueOrDefault(r.Id, []),
                CanManage = manageable.Contains(r.Id),
                InviteExpiresAt = expiryByUser.TryGetValue(r.Id, out var expires) ? expires : null
            }).ToList());
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListUsersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
