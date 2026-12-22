using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Features.Settings;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Settings;

public class CredentialOptionsResponse
{
    public CredentialSettings Settings { get; set; } = new();
    public RecordStamp Stamp { get; set; } = new(0, null, null);
    public string CompanyName { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
}

/// <summary>The defaults and limits, for the settings page and for the create forms.</summary>
public record GetCredentialOptionsQuery : IRequest<BaseResponse<CredentialOptionsResponse>>;

public record UpdateCredentialSettingsCommand(CredentialSettings Settings, int? Version = null) : IRequest<BaseResponse>;

public class UpdateCredentialSettingsValidator : AbstractValidator<UpdateCredentialSettingsCommand>
{
    public UpdateCredentialSettingsValidator()
    {
        var invalid = ErrorCode.FIELD_INVALID.ToString();
        RuleFor(x => x.Settings).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        When(x => x.Settings is not null, () =>
        {
            RuleFor(x => x.Settings.DefaultAuth).IsInEnum().WithMessage(invalid);
            RuleFor(x => x.Settings.DefaultExpiryDays).Must(v => CredentialLimits.DefaultExpiryDays.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.MaxExpiryDays).Must(v => CredentialLimits.MaxExpiryDays.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.DefaultExpiryDays).Must((c, v) => v <= c.Settings.MaxExpiryDays).WithMessage(invalid);
            RuleFor(x => x.Settings.MaxViews).InclusiveBetween(1, CredentialLimits.MaxViewsCeiling).WithMessage(invalid);
            RuleFor(x => x.Settings.DefaultViews).Must((c, v) => v >= 1 && v <= c.Settings.MaxViews).WithMessage(invalid);
            RuleFor(x => x.Settings.LockAfter).Must(v => CredentialLimits.LockAfter.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.CodeMinutes).Must(v => CredentialLimits.CodeMinutes.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.RevealSeconds).Must(v => CredentialLimits.RevealSeconds.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.RetentionDays).Must(v => CredentialLimits.RetentionDays.Contains(v)).WithMessage(invalid);
            RuleFor(x => x.Settings.MaxFileMb).InclusiveBetween(1, CredentialLimits.MaxFileMbCeiling).WithMessage(invalid);
            RuleFor(x => x.Settings.FileExtensions)
                .Must(l => l is { Count: > 0 and <= 30 } && l.All(e => e.Length is > 1 and <= 10 && e[0] == '.' && e.Skip(1).All(char.IsAsciiLetterOrDigit)))
                .WithMessage(invalid);
        });
    }
}

public class GetCredentialOptionsHandler(ISettingsService settings, CredentialAccess access, ICurrentUser current, ILogger<GetCredentialOptionsHandler> logger)
    : IRequestHandler<GetCredentialOptionsQuery, BaseResponse<CredentialOptionsResponse>>
{
    public async Task<BaseResponse<CredentialOptionsResponse>> Handle(GetCredentialOptionsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<CredentialOptionsResponse>();
        try
        {
            if (!await access.HasAnyAsync(current.UserId, ct, Perms.CredentialRequestsView, Perms.CredentialSharesView, Perms.CredentialTemplatesManage, Perms.CredentialSettingsManage))
            {
                response.Forbidden(ErrorCode.FORBIDDEN);
                return response;
            }
            var company = await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct);
            response.Ok(new CredentialOptionsResponse
            {
                Settings = await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct),
                Stamp = await settings.GetStampAsync(SettingsKeys.Credentials, ct),
                CompanyName = company.Name,
                TimeZone = company.TimeZone,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetCredentialOptionsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class UpdateCredentialSettingsHandler(ISettingsService settings, IAuditWriter audit, ILogger<UpdateCredentialSettingsHandler> logger)
    : IRequestHandler<UpdateCredentialSettingsCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateCredentialSettingsCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var value = request.Settings;
            value.FileExtensions = value.FileExtensions.Select(e => e.ToLowerInvariant()).Distinct().ToList();
            var before = await settings.SaveAsync(SettingsKeys.Credentials, value, ct, request.Version);
            await SettingsAudit.WriteAsync(audit, SettingsKeys.Credentials, before, value, [], ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateCredentialSettingsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
