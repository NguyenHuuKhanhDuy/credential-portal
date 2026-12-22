using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.InviteUser;

public record InviteUserCommand(string Email, string FullName, Guid? DepartmentId, List<Guid> RoleIds) : IRequest<BaseResponse<InviteUserResponse>>;

public class InviteUserResponse
{
    public Guid UserId { get; set; }
    public Guid InvitationId { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class InviteUserValidator : AbstractValidator<InviteUserCommand>
{
    public InviteUserValidator()
    {
        RuleFor(x => x.Email).EmailField();
        RuleFor(x => x.FullName).RequiredField().MaximumLength(200).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.RoleIds).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
    }
}

public class InviteUserHandler(IUnitOfWork uow, UserManager<AppUser> users, IInvitationTokenService tokens, IEmailJobScheduler jobs,
    ICurrentUser current, IOptions<AuthOptions> auth, IAuditWriter audit, ILogger<InviteUserHandler> logger, TimeProvider time, GrantGuard grant) : IRequestHandler<InviteUserCommand, BaseResponse<InviteUserResponse>>
{
    public async Task<BaseResponse<InviteUserResponse>> Handle(InviteUserCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<InviteUserResponse>();
        try
        {
            var email = request.Email.Trim();
            if (await users.FindByEmailAsync(email) is not null)
            {
                response.Conflict(ErrorCode.USER_EMAIL_EXISTS);
                return response;
            }
            if (request.DepartmentId is { } d && !await uow.Department.GetAll().AnyAsync(x => x.Id == d, ct))
            {
                response.BadRequest(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }
            var roleIds = request.RoleIds.Distinct().ToList();
            if (roleIds.Count == 0)
            {
                var defaultRoleId = await uow.Role.GetAll().Where(r => r.IsDefault).Select(r => r.Id).FirstOrDefaultAsync(ct);
                if (defaultRoleId != Guid.Empty)
                {
                    roleIds.Add(defaultRoleId);
                }
            }

            var foundRoles = await uow.Role.GetAll().Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct);
            if (foundRoles.Count != roleIds.Count)
            {
                response.BadRequest(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }

            var myDepartmentId = await uow.User.GetAll().Where(u => u.Id == current.UserId).Select(u => u.DepartmentId).FirstOrDefaultAsync(ct);
            if (!await grant.CanGrantRolesAsync(roleIds, ct) || !await grant.CanPlaceInDepartmentAsync(request.DepartmentId, myDepartmentId, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, FullName = request.FullName.Trim(), DepartmentId = request.DepartmentId, Status = UserStatus.Pending, LockoutEnabled = true };
            var invitation = new Invitation { Id = Guid.NewGuid(), UserId = user.Id, CreatedAt = time.GetUtcNow().UtcDateTime, ExpiresAt = time.GetUtcNow().UtcDateTime.AddDays(auth.Value.InvitationDays), InvitedBy = current.UserId };
            invitation.TokenHash = tokens.Hash(tokens.Create(invitation.Id));

            await using (var tx = await uow.BeginTransactionAsync(ct))
            {
                var created = await users.CreateAsync(user);
                if (!created.Succeeded)
                {
                    response.BadRequest(ErrorCode.FIELD_INVALID);
                    return response;
                }
                foreach (var rid in roleIds)
                {
                    uow.AddUserRole(user.Id, rid);
                }
                uow.Invitation.Add(invitation);
                await uow.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }

            jobs.EnqueueInvitation(user.Id, invitation.Id);
            await audit.WriteAsync(AuditAction.Create, "User", user.Id.ToString(), "user_invited", new { email, roles = roleIds }, ct: ct);
            response.Ok(new InviteUserResponse { UserId = user.Id, InvitationId = invitation.Id, ExpiresAt = invitation.ExpiresAt });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "InviteUserHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
