using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.GetUserDetail;

public record GetUserDetailQuery(Guid Id) : IRequest<BaseResponse<UserDetail>>;

public class UserDetail
{
    public int Version { get; set; }
    public string? VersionedBy { get; set; }
    public DateTime? VersionedAt { get; set; }
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? JobTitle { get; set; }
    public UserStatus Status { get; set; }
    public DateTime? LastActiveAt { get; set; }
    public DateTime JoinedAt { get; set; }
    public string? InvitedByName { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Department { get; set; }
    public int DepartmentChildCount { get; set; }

    /// <summary>Departments this person leads; the lock dialog warns about them.</summary>
    public List<string> HeadOf { get; set; } = [];

    public List<RoleChip> Roles { get; set; } = [];

    /// <summary>company, department, own or none: the widest data scope across the roles.</summary>
    public string DataScope { get; set; } = "none";

    /// <summary>both (administration and staff sites) or staff.</summary>
    public string SiteAccess { get; set; } = "staff";

    public bool TwoFactorEnabled { get; set; }
    public int ActivityCount { get; set; }
    public string? LockReason { get; set; }
    public DateTime? LockedAt { get; set; }

    /// <summary>A requested email change that the new address has not confirmed yet.</summary>
    public string? PendingEmail { get; set; }
    public DateTime? PendingEmailSentAt { get; set; }
    public DateTime? PendingEmailExpiresAt { get; set; }

    /// <summary>False when this person holds something the caller does not; only name, phone and job title can then be edited.</summary>
    public bool CanManage { get; set; } = true;
}

public class GetUserDetailHandler(IUnitOfWork uow, UserScope scope, IPermissionService permissions, ILogger<GetUserDetailHandler> logger, GrantGuard grant) : IRequestHandler<GetUserDetailQuery, BaseResponse<UserDetail>>
{
    public async Task<BaseResponse<UserDetail>> Handle(GetUserDetailQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<UserDetail>();
        try
        {
            var visible = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            var user = await visible.Where(u => u.Id == request.Id).Select(u => new
            {
                u.Id,
                u.Email,
                u.FullName,
                u.PhoneNumber,
                u.JobTitle,
                u.Status,
                u.LastActiveAt,
                u.CreatedAt,
                u.DepartmentId,
                Department = u.Department != null ? u.Department.Name : null,
                DepartmentPath = u.Department != null ? u.Department.Path : null,
                u.TwoFactorEnabled,
                u.LockReason,
                u.LockedAt,
                u.Version,
                u.VersionedBy,
                u.VersionedAt,
            }).FirstOrDefaultAsync(ct);
            if (user is null)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            var roles = await (from ur in uow.UserRoles
                               join r in uow.Role.GetAll().AsNoTracking() on ur.RoleId equals r.Id
                               where ur.UserId == user.Id
                               orderby r.Name
                               select new { Chip = new RoleChip(r.Id, r.Name!, r.Tint), r.Audience }).ToListAsync(ct);

            var invitedBy = await (from i in uow.Invitation.GetAll().AsNoTracking()
                                   join u in uow.User.GetAll().AsNoTracking() on i.InvitedBy equals u.Id
                                   where i.UserId == user.Id
                                   orderby i.CreatedAt
                                   select u.FullName).FirstOrDefaultAsync(ct);

            var effective = await permissions.GetAsync(user.Id, ct);
            var widest = effective.Scopes.Count == 0 ? (PermissionScope?)null : effective.Scopes.Values.Max();

            var childCount = 0;
            if (user.DepartmentPath is not null)
            {
                childCount = await uow.Department.GetAll().CountAsync(d => d.Path.StartsWith(user.DepartmentPath) && d.Path != user.DepartmentPath, ct);
            }

            var headOf = await uow.Department.GetAll().AsNoTracking().Where(d => d.HeadUserId == user.Id).OrderBy(d => d.Name).Select(d => d.Name).ToListAsync(ct);
            var pendingChange = await uow.EmailChange.GetAll().AsNoTracking().Where(c => c.UserId == user.Id && c.UsedAt == null && c.SupersededAt == null).OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync(ct);
            var activity = await uow.AuditLog.GetAll().CountAsync(a => a.ActorId == user.Id, ct);

            var canManage = await grant.CanManageUserAsync(user.Id, ct);

            response.Ok(new UserDetail
            {
                Version = user.Version,
                VersionedBy = user.VersionedBy,
                VersionedAt = user.VersionedAt,
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                JobTitle = user.JobTitle,
                Status = user.Status,
                LastActiveAt = user.LastActiveAt,
                JoinedAt = user.CreatedAt,
                InvitedByName = invitedBy,
                DepartmentId = user.DepartmentId,
                Department = user.Department,
                DepartmentChildCount = childCount,
                HeadOf = headOf,
                Roles = roles.Select(r => r.Chip).ToList(),
                DataScope = widest switch
                {
                    PermissionScope.Company => "company",
                    PermissionScope.Department => "department",
                    PermissionScope.Own => "own",
                    _ => "none",
                },
                SiteAccess = roles.Any(r => r.Audience == "both") ? "both" : "staff",
                TwoFactorEnabled = user.TwoFactorEnabled,
                ActivityCount = activity,
                LockReason = user.LockReason,
                LockedAt = user.LockedAt,
                PendingEmail = pendingChange?.NewEmail,
                PendingEmailSentAt = pendingChange?.CreatedAt,
                PendingEmailExpiresAt = pendingChange?.ExpiresAt,
                CanManage = canManage,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetUserDetailHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
