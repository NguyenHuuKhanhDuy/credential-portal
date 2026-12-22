using Portal.Application.Features.Settings;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Portal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetMe;

public record GetMeQuery : IRequest<BaseResponse<MeResponse>>;

public class PreferencesDto
{
    public string Language { get; set; } = "vi";
    public string Theme { get; set; } = "system";
    public string Density { get; set; } = "comfortable";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public string DateFormat { get; set; } = "locale";
}

public class MeResponse
{
    public int Version { get; set; }
    public string? VersionedBy { get; set; }
    public DateTime? VersionedAt { get; set; }
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public string? AvatarUrl { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsDepartmentHead { get; set; }
    public List<string> Roles { get; set; } = [];
    public List<string> Permissions { get; set; } = [];
    public Dictionary<string, string> Scopes { get; set; } = [];
    public bool TwoFactorEnabled { get; set; }
    public bool TwoFactorRequired { get; set; }
    public DateTime? TwoFactorRequiredBy { get; set; }
    public DateTime? TwoFactorEnabledAt { get; set; }
    public int RecoveryCodesLeft { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? PasswordChangedAt { get; set; }

    /// <summary>Minutes without activity after which the app signs the person out (Settings › Security).</summary>
    public int IdleSignOutMinutes { get; set; } = 120;
    public PreferencesDto Preferences { get; set; } = new();
}

public class GetMeHandler(UserManager<AppUser> users, ISettingsService settings, IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, ILogger<GetMeHandler> logger) : IRequestHandler<GetMeQuery, BaseResponse<MeResponse>>
{
    public async Task<BaseResponse<MeResponse>> Handle(GetMeQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<MeResponse>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var user = await uow.User.GetAll().AsNoTracking().Include(u => u.Department).FirstOrDefaultAsync(u => u.Id == uid, ct);
            if (user is null || user.Status != UserStatus.Active)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var perms = await permissions.GetAsync(uid, ct);
            var requires2fa = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == uid && r.RequiresTwoFactor select r.Id).AnyAsync(ct);
            var recoveryLeft = 0;
            if (user.TwoFactorEnabled)
            {
                recoveryLeft = await users.CountRecoveryCodesAsync(user);
            }
            response.Ok(new MeResponse
            {
                Version = user.Version,
                VersionedBy = user.VersionedBy,
                VersionedAt = user.VersionedAt,
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName,
                JobTitle = user.JobTitle,
                Department = user.Department?.Name,
                AvatarUrl = user.AvatarUrl,
                PhoneNumber = user.PhoneNumber,
                IsDepartmentHead = user.Department != null && user.Department.HeadUserId == user.Id,
                Roles = perms.Roles.ToList(),
                Permissions = perms.Codes.OrderBy(c => c).ToList(),
                Scopes = perms.Scopes.ToDictionary(k => k.Key, v => v.Value.ToString().ToLowerInvariant()),
                TwoFactorEnabled = user.TwoFactorEnabled,
                TwoFactorRequired = requires2fa,
                TwoFactorEnabledAt = user.TwoFactorEnabledAt,
                RecoveryCodesLeft = recoveryLeft,
                JoinedAt = user.CreatedAt,
                PasswordChangedAt = user.PasswordChangedAt,
                IdleSignOutMinutes = (await settings.GetAsync<SecuritySettings>(SettingsKeys.Security, ct)).IdleSignOutMinutes,
                TwoFactorRequiredBy = requires2fa && !user.TwoFactorEnabled ? user.TwoFactorRequiredBy : null,
                Preferences = new PreferencesDto { Language = user.PreferredLanguage, Theme = user.Theme, Density = user.Density, TimeZone = user.TimeZone, DateFormat = user.DateFormat },
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetMeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
