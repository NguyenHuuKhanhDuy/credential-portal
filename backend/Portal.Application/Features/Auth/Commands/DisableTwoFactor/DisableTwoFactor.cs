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

namespace Portal.Application.Features.Auth.Commands.DisableTwoFactor;

public record DisableTwoFactorCommand(string Password) : IRequest<BaseResponse>;

public class DisableTwoFactorValidator : AbstractValidator<DisableTwoFactorCommand>
{
    public DisableTwoFactorValidator()
    {
        RuleFor(x => x.Password).RequiredField();
    }
}

public class DisableTwoFactorHandler(UserManager<AppUser> users, ICurrentUser current, IUnitOfWork uow, IAuditWriter audit, ILogger<DisableTwoFactorHandler> logger)
    : IRequestHandler<DisableTwoFactorCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(DisableTwoFactorCommand request, CancellationToken ct)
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
            if (!user.TwoFactorEnabled)
            {
                response.BadRequest(ErrorCode.TWO_FACTOR_NOT_ENABLED);
                return response;
            }
            if (!await users.CheckPasswordAsync(user, request.Password))
            {
                response.BadRequest(ErrorCode.AUTH_PASSWORD_INCORRECT);
                return response;
            }

            // Roles that require 2FA (administrators) cannot turn it off.
            var requires = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == uid && r.RequiresTwoFactor select r.Id).AnyAsync(ct);
            if (requires)
            {
                response.Forbidden(ErrorCode.FORBIDDEN);
                return response;
            }

            await users.SetTwoFactorEnabledAsync(user, false);
            await users.ResetAuthenticatorKeyAsync(user);
            await audit.WriteAsync(AuditAction.Security, "Auth", uid.ToString(), "2fa_disabled", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DisableTwoFactorHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
