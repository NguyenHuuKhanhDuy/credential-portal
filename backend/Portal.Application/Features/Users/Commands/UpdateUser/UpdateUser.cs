using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.UpdateUser;

public record UpdateUserCommand(Guid Id, string FullName, string? JobTitle, Guid? DepartmentId, string? PhoneNumber = null, string? Email = null, int? Version = null) : IRequest<BaseResponse>;

public class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.FullName).RequiredField().MaximumLength(150).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.JobTitle).MaximumLength(150).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.PhoneNumber).MaximumLength(30).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        When(x => !string.IsNullOrWhiteSpace(x.Email), () => RuleFor(x => x.Email!).EmailField());
    }
}

public class UpdateUserHandler(IUnitOfWork uow, UserScope scope, IInvitationTokenService tokens, IEmailJobScheduler jobs, ICurrentUser current, IOptions<AuthOptions> auth, IAuditWriter audit, ILogger<UpdateUserHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<UpdateUserCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            // The edit scope (own / department / company) limits which people the caller may change.
            var visible = await scope.ApplyAsync(uow.User.GetAll(), Perms.UsersEdit, ct);
            var user = await visible.FirstOrDefaultAsync(u => u.Id == request.Id, ct);
            if (user is null)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }
            RecordVersion.Ensure(user, request.Version);
            if (request.DepartmentId is { } departmentId && !await uow.Department.GetAll().AnyAsync(d => d.Id == departmentId, ct))
            {
                response.BadRequest(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }

            if (!await grant.CanPlaceInDepartmentAsync(request.DepartmentId, user.DepartmentId, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            // A changed email never replaces the sign-in email right away: the new address has to confirm it first.
            var newEmail = request.Email?.Trim();
            var emailChanged = !string.IsNullOrEmpty(newEmail) && !string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            // Changing the address is enough to take the account over, so it follows the same rule as resetting its sign-in.
            if (emailChanged && !await grant.CanManageUserAsync(user.Id, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            if (emailChanged)
            {
                var normalized = newEmail!.ToUpperInvariant();
                var owner = await uow.User.GetAll().AsNoTracking().Where(u => u.NormalizedEmail == normalized && u.Id != user.Id).Select(u => u.FullName).FirstOrDefaultAsync(ct);
                if (owner is not null)
                {
                    response.Conflict(ErrorCode.USER_EMAIL_TAKEN_BY);
                    response.WithMessage(ErrorCode.USER_EMAIL_TAKEN_BY, owner);
                    return response;
                }
            }

            user.FullName = request.FullName.Trim();
            user.JobTitle = string.IsNullOrWhiteSpace(request.JobTitle) ? null : request.JobTitle.Trim();
            user.DepartmentId = request.DepartmentId;
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            EmailChange? change = null;
            if (emailChanged && user.Status == UserStatus.Pending)
            {
                // Not activated yet: nobody can sign in with the old address, so the new one replaces it (resend the invitation afterwards).
                user.Email = newEmail;
                user.NormalizedEmail = newEmail!.ToUpperInvariant();
                user.UserName = newEmail;
                user.NormalizedUserName = newEmail.ToUpperInvariant();
            }
            else if (emailChanged)
            {
                var now = time.GetUtcNow().UtcDateTime;
                var older = await uow.EmailChange.GetAll().Where(c => c.UserId == user.Id && c.UsedAt == null && c.SupersededAt == null).ToListAsync(ct);
                foreach (var o in older)
                {
                    o.SupersededAt = now;
                }
                change = new EmailChange { Id = Guid.NewGuid(), UserId = user.Id, NewEmail = newEmail!, CreatedAt = now, ExpiresAt = now.AddHours(auth.Value.EmailChangeHours), RequestedBy = current.UserId };
                change.TokenHash = tokens.Hash(tokens.Create(change.Id));
                uow.EmailChange.Add(change);
            }

            await uow.SaveChangesAsync(ct);
            if (change is not null)
            {
                jobs.EnqueueEmailChange(change.Id);
                jobs.EnqueueEmailChangeNotice(change.Id);
                await audit.WriteAsync(AuditAction.Security, "User", user.Id.ToString(), "email_change_requested", new { newEmail = change.NewEmail }, ct: ct);
            }
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateUserHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
