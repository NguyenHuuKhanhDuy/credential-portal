using System.Text;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.ResetPassword;

public record ResetPasswordCommand(Guid UserId, string Token, string NewPassword) : IRequest<BaseResponse>;

public class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.Token).RequiredField();
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

public class ResetPasswordHandler(UserManager<AppUser> users, IRefreshTokenService refresh, IAuditWriter audit, ILogger<ResetPasswordHandler> logger, TimeProvider time)
    : IRequestHandler<ResetPasswordCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var user = await users.FindByIdAsync(request.UserId.ToString());
            string token;
            try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token)); }
            catch (FormatException)
            {
                response.BadRequest(ErrorCode.AUTH_RESET_TOKEN_INVALID);
                return response;
            }
            if (user is null || user.Status != UserStatus.Active)
            {
                response.BadRequest(ErrorCode.AUTH_RESET_TOKEN_INVALID);
                return response;
            }
            var result = await users.ResetPasswordAsync(user, token, request.NewPassword);
            if (!result.Succeeded)
            {
                var weak = result.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal));
                response.BadRequest(weak ? ErrorCode.FIELD_PASSWORD_WEAK : ErrorCode.AUTH_RESET_TOKEN_INVALID);
                return response;
            }
            user.PasswordChangedAt = time.GetUtcNow().UtcDateTime;
            await users.UpdateAsync(user);
            // Token is single-use (SecurityStamp changes) and every existing session is revoked.
            await refresh.RevokeAllForUserAsync(user.Id, "password_reset", ct);
            await users.ResetAccessFailedCountAsync(user);
            await audit.WriteAsync(AuditAction.Security, "Auth", user.Id.ToString(), "password_reset", actorId: user.Id, actorName: user.FullName, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ResetPasswordHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
