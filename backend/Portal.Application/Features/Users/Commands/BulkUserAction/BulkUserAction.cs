using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.BulkUserAction;

public static class BulkActions
{
    public const string AssignRole = "assign_role";
    public const string Lock = "lock";
    public const string Unlock = "unlock";
}

public record BulkUserFilter(string? Search, UserStatus? Status, Guid? RoleId, Guid? DepartmentId, UserFilterExtra? More = null);

/// <summary>Targets are either explicit ids or a filter ("select all N"). RoleId is required for assign_role.</summary>
public record BulkUserActionCommand(string Action, List<Guid>? UserIds, BulkUserFilter? Filter, Guid? RoleId, string? Reason = null) : IRequest<BaseResponse<BulkUserActionResponse>>;

public class BulkRowResult
{
    public Guid UserId { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessageCode { get; set; }
}

public class BulkUserActionResponse
{
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public List<BulkRowResult> Rows { get; set; } = [];
}

public class BulkUserActionValidator : AbstractValidator<BulkUserActionCommand>
{
    public BulkUserActionValidator()
    {
        RuleFor(x => x.Action).Must(a => a is BulkActions.AssignRole or BulkActions.Lock or BulkActions.Unlock).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x).Must(x => (x.UserIds is { Count: > 0 }) != (x.Filter is not null)).WithMessage(ErrorCode.FIELD_INVALID.ToString()).OverridePropertyName("target");
        RuleFor(x => x.UserIds).Must(l => l is null || l.Count <= 1000).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.RoleId).NotEmpty().When(x => x.Action == BulkActions.AssignRole).WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Action == BulkActions.Lock).WithMessage(ErrorCode.LOCK_REASON_REQUIRED.ToString());
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class BulkUserActionHandler(
    IUnitOfWork uow,
    ICurrentUser current,
    IPermissionService permissions,
    AdminGuard guard,
    IRefreshTokenService refresh,
    IPermissionVersionService versions,
    IAuditWriter audit,
    ILogger<BulkUserActionHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<BulkUserActionCommand, BaseResponse<BulkUserActionResponse>>
{
    private const int MaxTargets = 5000;

    public async Task<BaseResponse<BulkUserActionResponse>> Handle(BulkUserActionCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<BulkUserActionResponse>();
        try
        {
            if (current.UserId is not { } me)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            // Each action needs its own permission, checked here because one endpoint serves several actions.
            var required = request.Action == BulkActions.AssignRole ? Perms.UsersAssignRole : Perms.UsersLock;
            if (!await permissions.HasAsync(me, required, ct))
            {
                response.Forbidden(ErrorCode.FORBIDDEN);
                return response;
            }

            var visible = await grant.VisibleAsync(uow.User.GetAll(), required, ct);
            if (request.Filter is { } f)
            {
                var path = await ListUsersHandler.DepartmentPathAsync(uow, f.DepartmentId, f.More, ct);
                visible = ListUsersHandler.Filter(visible, f.Search, f.Status, f.RoleId, f.DepartmentId, uow.UserRoles, time.GetUtcNow().UtcDateTime, f.More, path);
            }
            else
            {
                var wanted = request.UserIds!.Distinct().ToList();
                visible = visible.Where(u => wanted.Contains(u.Id));
            }
            var targets = await visible.OrderBy(u => u.FullName).Take(MaxTargets).ToListAsync(ct);

            AppRole? role = null;
            if (request.Action == BulkActions.AssignRole)
            {
                role = await uow.Role.GetAll().FirstOrDefaultAsync(r => r.Id == request.RoleId, ct);
                if (role is null)
                {
                    response.BadRequest(ErrorCode.ROLE_NOT_FOUND);
                    return response;
                }

                if (!await grant.CanGrantRolesAsync([role.Id], ct))
                {
                    response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                    return response;
                }
            }

            var result = new BulkUserActionResponse();
            foreach (var user in targets)
            {
                var error = await ApplyAsync(request.Action, user, role, me, request.Reason?.Trim(), ct);
                result.Rows.Add(new BulkRowResult { UserId = user.Id, Success = error is null, ErrorMessageCode = error?.ToString() });
            }
            result.Succeeded = result.Rows.Count(r => r.Success);
            result.Failed = result.Rows.Count - result.Succeeded;

            await audit.WriteAsync(AuditAction.Security, "User", null, "users_bulk_" + request.Action, new { succeeded = result.Succeeded, failed = result.Failed }, ct: ct);
            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "BulkUserActionHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private async Task<ErrorCode?> ApplyAsync(string action, AppUser user, AppRole? role, Guid me, string? reason, CancellationToken ct)
    {
        if (action == BulkActions.AssignRole && user.Id == me)
        {
            return ErrorCode.ROLE_SELF_CHANGE;
        }
        if (user.Id != me && !await grant.CanManageUserAsync(user.Id, ct))
        {
            return ErrorCode.PRIVILEGE_ESCALATION;
        }

        if (action == BulkActions.AssignRole)
        {
            if (await uow.UserRoles.AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == role!.Id, ct))
            {
                return null;
            }
            uow.AddUserRole(user.Id, role!.Id);
            await uow.SaveChangesAsync(ct);
            await versions.BumpAsync([user.Id], ct);
            return null;
        }

        if (user.Status == UserStatus.Pending)
        {
            return ErrorCode.USER_NOT_PENDING;
        }

        if (action == BulkActions.Lock)
        {
            if (user.Id == me)
            {
                return ErrorCode.CANNOT_LOCK_SELF;
            }
            if (user.Status == UserStatus.Active && await guard.IsAdminAsync(user.Id, ct) && await guard.ActiveAdminsExcludingAsync([user.Id], ct) < 1)
            {
                return ErrorCode.LAST_ADMIN;
            }
            if (user.Status != UserStatus.Locked)
            {
                user.Status = UserStatus.Locked;
                user.LockReason = reason;
                user.LockedAt = time.GetUtcNow().UtcDateTime;
                await uow.SaveChangesAsync(ct);
                await refresh.RevokeAllForUserAsync(user.Id, "user_locked", ct);
                await versions.BumpAsync([user.Id], ct);
            }
            return null;
        }

        if (user.Status == UserStatus.Locked)
        {
            user.Status = UserStatus.Active;
            user.LockReason = null;
            user.LockedAt = null;
            await uow.SaveChangesAsync(ct);
            await versions.BumpAsync([user.Id], ct);
        }
        return null;
    }
}
