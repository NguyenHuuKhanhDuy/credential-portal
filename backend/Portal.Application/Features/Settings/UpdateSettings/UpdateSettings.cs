using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Files;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Settings.UpdateSettings;

public record UpdateCompanyCommand(string Name, string? Logo, string DefaultLanguage, List<string> EnabledLanguages, string TimeZone, int? Version = null) : IRequest<BaseResponse>;

public record UpdateSecurityCommand(int PasswordMinLength, bool RequireMixedCase, bool BlockReuse, bool BlockLeaked, int IdleSignOutMinutes, List<Guid> TwoFactorRoleIds, int? Version = null) : IRequest<BaseResponse>;

public record UpdateMaintenanceCommand(DateTime? StartsAt, DateTime? EndsAt, string? Message, int NoticeHours, bool EmailOnNotice, bool ExemptSystemRoles, int? Version = null) : IRequest<BaseResponse>;

public static class SettingsLimits
{
    public static readonly string[] Languages = ["vi", "en"];
    public static readonly int[] PasswordLengths = [8, 12];
    public static readonly int[] IdleMinutes = [30, 120, 480];
    public static readonly int[] NoticeHours = [24, 72];
    public const int MaxLogoLength = 400_000;
}

public class UpdateCompanyValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString()).MaximumLength(200).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Logo).MaximumLength(SettingsLimits.MaxLogoLength).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Logo).Must(l => string.IsNullOrEmpty(l) || l.StartsWith("data:image/", StringComparison.Ordinal) || FileKeys.FromUrl(l) is not null).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.DefaultLanguage).Must(l => SettingsLimits.Languages.Contains(l)).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.EnabledLanguages).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.EnabledLanguages).Must(l => l.All(SettingsLimits.Languages.Contains)).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.TimeZone).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString()).MaximumLength(64).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class UpdateSecurityValidator : AbstractValidator<UpdateSecurityCommand>
{
    public UpdateSecurityValidator()
    {
        RuleFor(x => x.PasswordMinLength).Must(v => SettingsLimits.PasswordLengths.Contains(v)).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.IdleSignOutMinutes).Must(v => SettingsLimits.IdleMinutes.Contains(v)).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.TwoFactorRoleIds).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
    }
}

public class UpdateMaintenanceValidator : AbstractValidator<UpdateMaintenanceCommand>
{
    public UpdateMaintenanceValidator()
    {
        RuleFor(x => x.NoticeHours).Must(v => SettingsLimits.NoticeHours.Contains(v)).WithMessage(ErrorCode.FIELD_INVALID.ToString());
        RuleFor(x => x.Message).MaximumLength(300).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.EndsAt).NotNull().When(x => x.StartsAt is not null).WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.StartsAt).NotNull().When(x => x.EndsAt is not null).WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x).Must(x => x.StartsAt is null || x.EndsAt is null || x.EndsAt > x.StartsAt).WithMessage(ErrorCode.FIELD_INVALID.ToString()).OverridePropertyName("EndsAt");
    }
}

public class UpdateCompanyHandler(ISettingsService settings, IAuditWriter audit, IUserNotifier notifications, ICurrentUser caller, ImageStore images, ILogger<UpdateCompanyHandler> logger) : IRequestHandler<UpdateCompanyCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateCompanyCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        ImageChange? image = null;
        try
        {
            var languages = request.EnabledLanguages.Distinct().ToList();
            if (!languages.Contains(request.DefaultLanguage))
            {
                languages.Add(request.DefaultLanguage);
            }

            var current = await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct);
            image = await images.PrepareAsync(current.Logo, request.Logo, "logos", ImageStore.LogoTypes, ct);
            if (image.Error is { } imageError)
            {
                response.BadRequest(imageError);
                return response;
            }

            var value = new CompanySettings
            {
                Name = request.Name.Trim(),
                Logo = image.Value,
                DefaultLanguage = request.DefaultLanguage,
                EnabledLanguages = languages,
                TimeZone = request.TimeZone,
            };
            var before = await settings.SaveAsync(SettingsKeys.Company, value, ct, request.Version);
            await images.CommitAsync(image, ct);
            // Saved: the new file is in use from here on.
            image = null;
            await SettingsAudit.WriteAsync(audit, SettingsKeys.Company, before, value, ["logo"], ct);
            await notifications.PublishAsync(NotificationTypes.SettingsChanged, new Dictionary<string, string> { ["actor"] = caller.DisplayName, ["group"] = "company" }, "/admin/settings/company", caller.UserId, ct: ct);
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
            ex.LogError(logger, "UpdateCompanyHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class UpdateSecurityHandler(ISettingsService settings, IUnitOfWork uow, IAuditWriter audit, IUserNotifier notifications, ICurrentUser caller, ILogger<UpdateSecurityHandler> logger) : IRequestHandler<UpdateSecurityCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateSecurityCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var current = await settings.GetAsync<SecuritySettings>(SettingsKeys.Security, ct);
            var value = new SecuritySettings
            {
                PasswordMinLength = request.PasswordMinLength,
                RequireMixedCase = request.RequireMixedCase,
                BlockReuse = request.BlockReuse,
                BlockLeaked = request.BlockLeaked,
                TwoFactorGraceDays = current.TwoFactorGraceDays,
                IdleSignOutMinutes = request.IdleSignOutMinutes,
            };
            var before = await settings.SaveAsync(SettingsKeys.Security, value, ct, request.Version);
            await SettingsAudit.WriteAsync(audit, SettingsKeys.Security, before, value, [], ct);

            var roles = await uow.Role.GetAll().Where(r => !r.IsSystem).ToListAsync(ct);
            var changed = new List<string>();
            foreach (var role in roles)
            {
                var required = request.TwoFactorRoleIds.Contains(role.Id);
                if (role.RequiresTwoFactor != required)
                {
                    role.RequiresTwoFactor = required;
                    changed.Add(role.Name!);
                }
            }
            if (changed.Count > 0)
            {
                await uow.SaveChangesAsync(ct);
                await audit.WriteAsync(AuditAction.Update, "Settings", SettingsKeys.Security, "settings_two_factor_roles", new[] { new { field = "twoFactorRoles", old = (string?)null, @new = string.Join(", ", changed), secret = false } }, ct: ct);
            }
            await notifications.PublishAsync(NotificationTypes.SettingsChanged, new Dictionary<string, string> { ["actor"] = caller.DisplayName, ["group"] = "security" }, "/admin/settings/security", caller.UserId, ct: ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateSecurityHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class UpdateMaintenanceHandler(ISettingsService settings, IAuditWriter audit, IUserNotifier notifications, ILogger<UpdateMaintenanceHandler> logger) : IRequestHandler<UpdateMaintenanceCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateMaintenanceCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var value = new MaintenanceSettings
            {
                StartsAt = request.StartsAt is null ? null : DateTime.SpecifyKind(request.StartsAt.Value, DateTimeKind.Utc),
                EndsAt = request.EndsAt is null ? null : DateTime.SpecifyKind(request.EndsAt.Value, DateTimeKind.Utc),
                Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
                NoticeHours = request.NoticeHours,
                EmailOnNotice = request.EmailOnNotice,
                ExemptSystemRoles = request.ExemptSystemRoles,
            };
            var before = await settings.SaveAsync(SettingsKeys.Maintenance, value, ct, request.Version);
            await SettingsAudit.WriteAsync(audit, SettingsKeys.Maintenance, before, value, [], ct);
            if (value.StartsAt is not null && value.EndsAt is not null)
            {
                await notifications.PublishAsync(
                    NotificationTypes.Maintenance,
                    new Dictionary<string, string> { ["startsAt"] = value.StartsAt.Value.ToString("o"), ["endsAt"] = value.EndsAt.Value.ToString("o"), ["message"] = value.Message ?? string.Empty },
                    null,
                    null,
                    ct: ct);
            }
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateMaintenanceHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
