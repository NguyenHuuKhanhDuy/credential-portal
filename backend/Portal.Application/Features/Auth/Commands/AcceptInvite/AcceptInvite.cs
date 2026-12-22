using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.AcceptInvite;

public record AcceptInviteCommand(string Token, string Password) : IRequest<BaseResponse>;

public class AcceptInviteValidator : AbstractValidator<AcceptInviteCommand>
{
    public AcceptInviteValidator()
    {
        RuleFor(x => x.Token).RequiredField();
        RuleFor(x => x.Password).StrongPassword();
    }
}

public class AcceptInviteHandler(IUnitOfWork uow, UserManager<AppUser> users, IInvitationTokenService tokens, IAuditWriter audit, IUserNotifier notifications, ILogger<AcceptInviteHandler> logger, TimeProvider time)
    : IRequestHandler<AcceptInviteCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(AcceptInviteCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var hash = tokens.Hash(request.Token);
            var inv = await uow.Invitation.GetAll().FirstOrDefaultAsync(i => i.TokenHash == hash, ct);
            if (inv is null || inv.UsedAt != null || inv.SupersededAt != null)
            {
                response.BadRequest(ErrorCode.INVITATION_INVALID);
                return response;
            }
            if (inv.ExpiresAt <= time.GetUtcNow().UtcDateTime)
            {
                response.BadRequest(ErrorCode.INVITATION_EXPIRED);
                return response;
            }

            var user = await users.FindByIdAsync(inv.UserId.ToString());
            if (user is null || user.Status != UserStatus.Pending)
            {
                response.BadRequest(ErrorCode.INVITATION_INVALID);
                return response;
            }

            if (ContainsPersonalData(request.Password, user))
            {
                response.BadRequest(ErrorCode.FIELD_PASSWORD_WEAK);
                return response;
            }

            var add = await users.AddPasswordAsync(user, request.Password);
            if (!add.Succeeded)
            {
                response.BadRequest(ErrorCode.FIELD_PASSWORD_WEAK);
                return response;
            }

            user.PasswordChangedAt = time.GetUtcNow().UtcDateTime;
            user.Status = UserStatus.Active;
            user.EmailConfirmed = true;
            inv.UsedAt = time.GetUtcNow().UtcDateTime;
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "invitation_accepted", actorId: user.Id, actorName: user.FullName, ct: ct);
            await notifications.PublishAsync(NotificationTypes.InviteAccepted, new Dictionary<string, string> { ["user"] = user.FullName }, $"/admin/users/{user.Id}", user.Id, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "AcceptInviteHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private static bool ContainsPersonalData(string password, AppUser user)
    {
        var local = (user.Email ?? string.Empty).Split('@')[0];
        if (local.Length >= 3 && password.Contains(local, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var part in user.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Length >= 3 && password.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
