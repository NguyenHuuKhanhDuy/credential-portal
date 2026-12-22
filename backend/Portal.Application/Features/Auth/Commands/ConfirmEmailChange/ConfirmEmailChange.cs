using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.ConfirmEmailChange;

public record ConfirmEmailChangeCommand(string Token) : IRequest<BaseResponse>;

public class ConfirmEmailChangeValidator : AbstractValidator<ConfirmEmailChangeCommand>
{
    public ConfirmEmailChangeValidator()
    {
        RuleFor(x => x.Token).RequiredField();
    }
}

public class ConfirmEmailChangeHandler(IUnitOfWork uow, UserManager<AppUser> users, IInvitationTokenService tokens, IAuditWriter audit, ILogger<ConfirmEmailChangeHandler> logger, TimeProvider time)
    : IRequestHandler<ConfirmEmailChangeCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ConfirmEmailChangeCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var hash = tokens.Hash(request.Token);
            var change = await uow.EmailChange.GetAll().FirstOrDefaultAsync(c => c.TokenHash == hash, ct);
            if (change is null || change.UsedAt != null || change.SupersededAt != null)
            {
                response.BadRequest(ErrorCode.EMAIL_CHANGE_INVALID);
                return response;
            }
            if (change.ExpiresAt <= time.GetUtcNow().UtcDateTime)
            {
                response.BadRequest(ErrorCode.EMAIL_CHANGE_EXPIRED);
                return response;
            }

            var user = await users.FindByIdAsync(change.UserId.ToString());
            if (user is null)
            {
                response.BadRequest(ErrorCode.EMAIL_CHANGE_INVALID);
                return response;
            }

            var taken = await users.FindByEmailAsync(change.NewEmail);
            if (taken is not null && taken.Id != user.Id)
            {
                response.Conflict(ErrorCode.USER_EMAIL_EXISTS);
                return response;
            }

            var oldEmail = user.Email;
            var usedAsUserName = string.Equals(user.UserName, oldEmail, StringComparison.OrdinalIgnoreCase);
            await users.SetEmailAsync(user, change.NewEmail);
            if (usedAsUserName)
            {
                await users.SetUserNameAsync(user, change.NewEmail);
            }
            user.EmailConfirmed = true;
            change.UsedAt = time.GetUtcNow().UtcDateTime;
            await users.UpdateAsync(user);
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Security, "User", user.Id.ToString(), "email_changed", new { from = oldEmail, to = change.NewEmail }, actorId: user.Id, actorName: user.FullName, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ConfirmEmailChangeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
