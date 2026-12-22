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

namespace Portal.Application.Features.Auth.Commands.ConfirmTwoFactorSetup;

public record ConfirmTwoFactorSetupCommand(string Code) : IRequest<BaseResponse<RecoveryCodesResponse>>;

public class RecoveryCodesResponse
{
    public List<string> RecoveryCodes { get; set; } = [];
}

public class ConfirmTwoFactorSetupValidator : AbstractValidator<ConfirmTwoFactorSetupCommand>
{
    public ConfirmTwoFactorSetupValidator()
    {
        RuleFor(x => x.Code).RequiredField().MaximumLength(10).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class ConfirmTwoFactorSetupHandler(UserManager<AppUser> users, ICurrentUser current, IAuditWriter audit, ILogger<ConfirmTwoFactorSetupHandler> logger, TimeProvider time)
    : IRequestHandler<ConfirmTwoFactorSetupCommand, BaseResponse<RecoveryCodesResponse>>
{
    public async Task<BaseResponse<RecoveryCodesResponse>> Handle(ConfirmTwoFactorSetupCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<RecoveryCodesResponse>();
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
            if (user.TwoFactorEnabled)
            {
                response.Conflict(ErrorCode.TWO_FACTOR_ALREADY_ENABLED);
                return response;
            }

            var code = request.Code.Replace(" ", string.Empty);
            if (!await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code))
            {
                response.BadRequest(ErrorCode.AUTH_2FA_INVALID);
                return response;
            }
            await users.SetTwoFactorEnabledAsync(user, true);
            user.TwoFactorEnabledAt = time.GetUtcNow().UtcDateTime;
            await users.UpdateAsync(user);
            var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10) ?? [];
            await audit.WriteAsync(AuditAction.Security, "Auth", uid.ToString(), "2fa_enabled", ct: ct);
            response.Ok(new RecoveryCodesResponse { RecoveryCodes = codes.ToList() });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ConfirmTwoFactorSetupHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
