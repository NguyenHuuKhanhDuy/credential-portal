using Portal.Application.Common.Files;
using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.UpdateProfile;

public record UpdateProfileCommand(string FullName, string? PhoneNumber, string? AvatarUrl, int? Version = null) : IRequest<BaseResponse>;

public class UpdateProfileValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileValidator()
    {
        RuleFor(x => x.FullName).RequiredField().MaximumLength(80).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.PhoneNumber).MaximumLength(30).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.AvatarUrl).MaximumLength(400_000).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.AvatarUrl).Must(a => string.IsNullOrEmpty(a) || a.StartsWith("data:image/", StringComparison.Ordinal) || FileKeys.FromUrl(a) is not null).WithMessage(ErrorCode.FIELD_INVALID.ToString());
    }
}

public class UpdateProfileHandler(IUnitOfWork uow, ICurrentUser current, ImageStore images, ILogger<UpdateProfileHandler> logger) : IRequestHandler<UpdateProfileCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        ImageChange? image = null;
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var user = await uow.User.GetAll().FirstOrDefaultAsync(u => u.Id == uid, ct);
            if (user is null)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            RecordVersion.Ensure(user, request.Version);
            user.FullName = request.FullName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            image = await images.PrepareAsync(user.AvatarUrl, request.AvatarUrl, "avatars", ImageStore.AvatarTypes, ct);
            if (image.Error is { } imageError)
            {
                response.BadRequest(imageError);
                return response;
            }

            user.AvatarUrl = image.Value;
            await uow.SaveChangesAsync(ct);
            await images.CommitAsync(image, ct);
            // Saved: the new file is in use from here on.
            image = null;
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            await images.RollbackAsync(image, CancellationToken.None);
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            await images.RollbackAsync(image, CancellationToken.None);
            ex.LogError(logger, "UpdateProfileHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
