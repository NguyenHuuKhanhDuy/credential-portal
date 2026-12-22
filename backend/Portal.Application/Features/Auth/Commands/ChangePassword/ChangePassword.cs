using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.ChangePassword;

public record ChangePasswordCommand(string CurrentPassword, string NewPassword, bool SignOutOthers) : IRequest<BaseResponse>;

public class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.CurrentPassword).RequiredField();
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

public class ChangePasswordHandler(UserManager<AppUser> users, ICurrentUser current, IUnitOfWork uow, IAuditWriter audit, ILogger<ChangePasswordHandler> logger, TimeProvider time)
    : IRequestHandler<ChangePasswordCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var user = await users.FindByIdAsync(uid.ToString());
            if (user is null)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                var wrong = result.Errors.Any(e => e.Code == "PasswordMismatch");
                response.BadRequest(wrong ? ErrorCode.AUTH_PASSWORD_INCORRECT : ErrorCode.FIELD_PASSWORD_WEAK);
                return response;
            }

            user.PasswordChangedAt = time.GetUtcNow().UtcDateTime;
            await users.UpdateAsync(user);

            if (request.SignOutOthers)
            {
                var now = time.GetUtcNow().UtcDateTime;
                var others = uow.RefreshToken.GetAll().Where(t => t.UserId == uid && t.RevokedAt == null && (current.SessionId == null || t.FamilyId != current.SessionId)).ToList();
                foreach (var t in others) { t.RevokedAt = now; t.RevokedReason = "password_changed"; }
                await uow.SaveChangesAsync(ct);
            }
            await audit.WriteAsync(AuditAction.Security, "Auth", uid.ToString(), "password_changed", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ChangePasswordHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
