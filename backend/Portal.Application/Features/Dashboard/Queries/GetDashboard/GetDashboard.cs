using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Settings;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Dashboard.Queries.GetDashboard;

public record GetDashboardQuery : IRequest<BaseResponse<DashboardResponse>>;

public class DashboardResponse
{
    /// <summary>Work the viewer can act on. Empty when there is nothing to do.</summary>
    public List<DashboardTodo> Todos { get; set; } = new();
    /// <summary>Null when the viewer may not see user figures.</summary>
    public DashboardUsers? Users { get; set; }
    /// <summary>Null when the viewer may not read the audit log.</summary>
    public List<DashboardActivity>? RecentActivity { get; set; }
    /// <summary>Null when setup is complete or the viewer cannot do the setup work.</summary>
    public DashboardSetup? Setup { get; set; }
}

public class DashboardTodo
{
    /// <summary>"pending_invites", "missing_two_factor", "no_department" or "locked_accounts"; the client builds the text.</summary>
    public string Key { get; set; } = string.Empty;
    public int Count { get; set; }
    /// <summary>Second figure of the row: invitations expiring within 2 days, or accounts that locked themselves out today.</summary>
    public int Extra { get; set; }
    /// <summary>Deadline of the row, when it has one (2FA grace period).</summary>
    public DateTime? Deadline { get; set; }
}

public class DashboardUsers
{
    public int Total { get; set; }
    public int AddedLast7Days { get; set; }
    public int Active { get; set; }
    public int Pending { get; set; }
    public int Locked { get; set; }
}

public class DashboardActivity
{
    public Guid Id { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime At { get; set; }
}

public class DashboardSetup
{
    public int Completed { get; set; }
    public int Total { get; set; }
    /// <summary>All steps in order; Done tells which are finished.</summary>
    public List<DashboardSetupStep> Steps { get; set; } = new();
}

public class DashboardSetupStep
{
    /// <summary>"company", "department", "invite_users" or "two_factor".</summary>
    public string Key { get; set; } = string.Empty;
    public bool Done { get; set; }
}

public class GetDashboardHandler(
    IUnitOfWork uow,
    IPermissionService permissions,
    ICurrentUser current,
    IOptions<AuthOptions> auth,
    ISettingsService settings,
    TimeProvider time,
    ILogger<GetDashboardHandler> logger)
    : IRequestHandler<GetDashboardQuery, BaseResponse<DashboardResponse>>
{
    private const int RecentActivityCount = 4;
    private const int ExpiringInvitationDays = 2;

    public async Task<BaseResponse<DashboardResponse>> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<DashboardResponse>();
        try
        {
            if (current.UserId is not { } userId)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var granted = await permissions.GetAsync(userId, ct);
            var now = time.GetUtcNow().UtcDateTime;
            var result = new DashboardResponse();

            if (granted.Codes.Contains(Perms.UsersView))
            {
                result.Users = await LoadUsersAsync(now, ct);
            }

            await AddTodosAsync(result, granted.Codes, now, ct);

            if (granted.Codes.Contains(Perms.AuditView))
            {
                result.RecentActivity = await uow.AuditLog.GetAll()
                    .AsNoTracking()
                    .OrderByDescending(a => a.At)
                    .Take(RecentActivityCount)
                    .Select(a => new DashboardActivity { Id = a.Id, ActorName = a.ActorName, Summary = a.Summary, At = a.At })
                    .ToListAsync(ct);
            }

            if (granted.Codes.Contains(Perms.UsersInvite))
            {
                result.Setup = await LoadSetupAsync(ct);
            }

            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetDashboardHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }

    private async Task<DashboardUsers> LoadUsersAsync(DateTime now, CancellationToken ct)
    {
        var users = uow.User.GetAll().AsNoTracking();
        var weekAgo = now.AddDays(-7);
        return new DashboardUsers
        {
            Total = await users.CountAsync(ct),
            AddedLast7Days = await users.CountAsync(u => u.CreatedAt >= weekAgo, ct),
            Active = await users.CountAsync(u => u.Status == UserStatus.Active, ct),
            Pending = await users.CountAsync(u => u.Status == UserStatus.Pending, ct),
            Locked = await users.CountAsync(u => u.Status == UserStatus.Locked, ct)
        };
    }

    private async Task AddTodosAsync(DashboardResponse result, IReadOnlySet<string> codes, DateTime now, CancellationToken ct)
    {
        var users = uow.User.GetAll().AsNoTracking();

        if (codes.Contains(Perms.UsersInvite))
        {
            var pending = await users.CountAsync(u => u.Status == UserStatus.Pending, ct);
            if (pending > 0)
            {
                var soon = now.AddDays(ExpiringInvitationDays);
                var expiring = await uow.Invitation.GetAll().CountAsync(i => i.UsedAt == null && i.SupersededAt == null && i.ExpiresAt > now && i.ExpiresAt <= soon, ct);
                result.Todos.Add(new DashboardTodo { Key = "pending_invites", Count = pending, Extra = expiring });
            }
        }

        if (codes.Contains(Perms.UsersView))
        {
            var requiring = uow.Role.GetAll().Where(r => r.RequiresTwoFactor).Select(r => r.Id);
            var missing = users.Where(u => u.Status == UserStatus.Active && !u.TwoFactorEnabled && uow.UserRoles.Any(ur => ur.UserId == u.Id && requiring.Contains(ur.RoleId)));
            var missingCount = await missing.CountAsync(ct);
            if (missingCount > 0)
            {
                var deadline = await missing.Where(u => u.TwoFactorRequiredBy != null).MinAsync(u => u.TwoFactorRequiredBy, ct);
                result.Todos.Add(new DashboardTodo { Key = "missing_two_factor", Count = missingCount, Deadline = deadline });
            }
        }

        if (codes.Contains(Perms.UsersEdit))
        {
            var unplaced = await users.CountAsync(u => u.Status != UserStatus.Locked && u.DepartmentId == null, ct);
            if (unplaced > 0)
            {
                result.Todos.Add(new DashboardTodo { Key = "no_department", Count = unplaced });
            }
        }

        if (codes.Contains(Perms.UsersLock))
        {
            var locked = await users.CountAsync(u => u.Status == UserStatus.Locked, ct);
            if (locked > 0)
            {
                // A temporary lockout ends LockoutMinutes after it started, so today's ones end after today's start plus that.
                var endsAfter = new DateTimeOffset(now.Date.AddMinutes(auth.Value.LockoutMinutes), TimeSpan.Zero);
                var autoToday = await users.CountAsync(u => u.LockoutEnd != null && u.LockoutEnd >= endsAfter, ct);
                result.Todos.Add(new DashboardTodo { Key = "locked_accounts", Count = locked, Extra = autoToday });
            }
        }
    }

    private async Task<DashboardSetup?> LoadSetupAsync(CancellationToken ct)
    {
        var steps = new List<DashboardSetupStep>
        {
            new() { Key = "company", Done = !string.IsNullOrWhiteSpace((await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct)).Name) },
            new() { Key = "department", Done = await uow.Department.GetAll().AnyAsync(ct) },
            new() { Key = "invite_users", Done = await uow.Invitation.GetAll().AnyAsync(ct) },
            new() { Key = "two_factor", Done = await uow.Role.GetAll().AnyAsync(r => r.RequiresTwoFactor, ct) }
        };
        var completed = steps.Count(s => s.Done);
        if (completed == steps.Count)
        {
            return null;
        }

        return new DashboardSetup { Completed = completed, Total = steps.Count, Steps = steps };
    }
}
