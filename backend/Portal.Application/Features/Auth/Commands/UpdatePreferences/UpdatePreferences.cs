using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Commands.UpdatePreferences;

public record UpdatePreferencesCommand(string Language, string Theme, string Density, string TimeZone, string DateFormat) : IRequest<BaseResponse>;

public class UpdatePreferencesValidator : AbstractValidator<UpdatePreferencesCommand>
{
    public UpdatePreferencesValidator()
    {
        var invalid = ErrorCode.PREFERENCE_INVALID.ToString();
        RuleFor(x => x.Language).Must(v => v is "vi" or "en").WithMessage(invalid);
        RuleFor(x => x.Theme).Must(v => v is "light" or "dark" or "system").WithMessage(invalid);
        RuleFor(x => x.Density).Must(v => v is "comfortable" or "compact").WithMessage(invalid);
        RuleFor(x => x.DateFormat).Must(v => v is "locale" or "dmy" or "mdy" or "ymd").WithMessage(invalid);
        RuleFor(x => x.TimeZone).Must(v => !string.IsNullOrWhiteSpace(v) && v.Length <= 64 && TimeZoneExists(v)).WithMessage(invalid);
    }

    private static bool TimeZoneExists(string id) { try { TimeZoneInfo.FindSystemTimeZoneById(id); return true; } catch { return false; } }
}

public class UpdatePreferencesHandler(IUnitOfWork uow, ICurrentUser current, ILogger<UpdatePreferencesHandler> logger) : IRequestHandler<UpdatePreferencesCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdatePreferencesCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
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
            user.PreferredLanguage = request.Language;
            user.Theme = request.Theme;
            user.Density = request.Density;
            user.TimeZone = request.TimeZone;
            user.DateFormat = request.DateFormat;
            await uow.SaveChangesAsync(ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdatePreferencesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
