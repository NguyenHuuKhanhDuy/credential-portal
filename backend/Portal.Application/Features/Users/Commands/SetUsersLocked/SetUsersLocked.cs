using Portal.Application.Permissions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Application.Common.Services;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.SetUsersLocked;

public record SetUsersLockedCommand(List<Guid> UserIds, bool Locked, string? Reason = null) : IRequest<BaseResponse<SetUsersLockedResult>>;

public static class LockSkipReason
{
    /// <summary>The person holds something the caller does not.</summary>
    public const string Beyond = "beyond";

    /// <summary>The invitation has not been accepted yet.</summary>
    public const string Pending = "pending";
}

public record LockSkipped(Guid Id, string FullName, string Reason);

public class SetUsersLockedResult
{
    public int Changed { get; set; }
    public List<LockSkipped> Skipped { get; set; } = [];
}

public class SetUsersLockedValidator : AbstractValidator<SetUsersLockedCommand>
{
    public SetUsersLockedValidator()
    {
        RuleFor(x => x.UserIds).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString()).Must(l => l.Count <= 500).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.Reason).NotEmpty().WithMessage(ErrorCode.LOCK_REASON_REQUIRED.ToString()).When(x => x.Locked);
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class SetUsersLockedHandler(IUnitOfWork uow, ICurrentUser current, AdminGuard guard, IRefreshTokenService refresh, IPermissionVersionService versions, IAuditWriter audit, IUserNotifier notifications, IEmailJobScheduler emails, ILogger<SetUsersLockedHandler> logger, TimeProvider time, GrantGuard grant)
    : IRequestHandler<SetUsersLockedCommand, BaseResponse<SetUsersLockedResult>>
{
    public async Task<BaseResponse<SetUsersLockedResult>> Handle(SetUsersLockedCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<SetUsersLockedResult>();
        try
        {
            var ids = request.UserIds.Distinct().ToList();
            if (request.Locked && current.UserId is { } me && ids.Contains(me))
            {
                response.BadRequest(ErrorCode.CANNOT_LOCK_SELF);
                return response;
            }

            var visible = await grant.VisibleAsync(uow.User.GetAll(), Perms.UsersLock, ct);
            var found = await visible.Where(u => ids.Contains(u.Id)).ToListAsync(ct);
            var manageable = await grant.ManageableUserIdsAsync(found.Select(u => u.Id).ToList(), ct);
            var targets = found.Where(u => u.Status != UserStatus.Pending && manageable.Contains(u.Id)).ToList();
            var skipped = found.Where(u => u.Status == UserStatus.Pending || !manageable.Contains(u.Id))
                .Select(u => new LockSkipped(u.Id, u.FullName, manageable.Contains(u.Id) ? LockSkipReason.Pending : LockSkipReason.Beyond))
                .ToList();
            if (targets.Count == 0)
            {
                if (skipped.Any(s => s.Reason == LockSkipReason.Beyond))
                {
                    response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                    return response;
                }

                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            if (request.Locked)
            {
                var affected = targets.Select(t => t.Id).ToList();
                if (await guard.ActiveAdminsExcludingAsync(affected, ct) < 1)
                {
                    response.Conflict(ErrorCode.LAST_ADMIN);
                    return response;
                }
            }

            var newStatus = request.Locked ? UserStatus.Locked : UserStatus.Active;
            var reason = request.Locked ? request.Reason?.Trim() : null;
            foreach (var u in targets.Where(t => t.Status != newStatus))
            {
                u.Status = newStatus;
                u.LockReason = reason;
                u.LockedAt = request.Locked ? time.GetUtcNow().UtcDateTime : null;
            }
            await uow.SaveChangesAsync(ct);

            await versions.BumpAsync(targets.Select(t => t.Id), ct);
            if (request.Locked)
            {
                foreach (var u in targets)
                {
                    await refresh.RevokeAllForUserAsync(u.Id, "user_locked", ct);
                }
            }
            await audit.WriteAsync(AuditAction.Security, "User", string.Join(',', targets.Select(t => t.Id)), request.Locked ? "users_locked" : "users_unlocked", new { count = targets.Count, reason }, ct: ct);
            if (request.Locked)
            {
                foreach (var u in targets)
                {
                    emails.EnqueueAccountLocked(u.Id);
                    await notifications.PublishAsync(NotificationTypes.UserLocked, new Dictionary<string, string> { ["user"] = u.FullName }, $"/admin/users/{u.Id}", current.UserId, ct: ct);
                }
            }
            response.Ok(new SetUsersLockedResult { Changed = targets.Count, Skipped = skipped });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SetUsersLockedHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
