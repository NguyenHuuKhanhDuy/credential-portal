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

namespace Portal.Application.Features.Auth.Commands.ForgotPassword;

public record ForgotPasswordCommand(string Email) : IRequest<BaseResponse>;

public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator()
    {
        RuleFor(x => x.Email).EmailField();
    }
}

/// <summary>Always succeeds, whether or not the email exists, so account existence is not leaked.</summary>
public class ForgotPasswordHandler(UserManager<AppUser> users, IEmailJobScheduler jobs, ILogger<ForgotPasswordHandler> logger) : IRequestHandler<ForgotPasswordCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is not null && user.Status == UserStatus.Active)
            {
                jobs.EnqueuePasswordReset(user.Id);
            }
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ForgotPasswordHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
