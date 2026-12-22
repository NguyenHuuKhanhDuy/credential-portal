using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Application.Localization;
using Portal.Infrastructure.Email;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Infrastructure.Jobs;

/// <summary>Email jobs (run by the Hangfire server in the API). Tokens are rebuilt at send time so they never sit in the queue.</summary>
public class EmailJobs(
    IUnitOfWork uow,
    UserManager<AppUser> users,
    IInvitationTokenService invitationTokens,
    IEmailSender sender,
    IOptions<AppOptions> app,
    IOptions<AuthOptions> auth,
    LabelCatalog labels,
    ILogger<EmailJobs> logger, TimeProvider time)
{
    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendInvitationAsync(Guid userId, Guid invitationId)
    {
        var inv = await uow.Invitation.GetAll().FirstOrDefaultAsync(i => i.Id == invitationId);
        var user = await users.FindByIdAsync(userId.ToString());
        if (inv is null || user is null || inv.UsedAt != null || inv.SupersededAt != null || inv.ExpiresAt <= time.GetUtcNow().UtcDateTime)
        {
            logger.LogInformation("Invitation {InvitationId} no longer valid; email skipped", invitationId);
            return;
        }
        var raw = invitationTokens.Create(inv.Id);
        var link = $"{app.Value.FrontendBaseUrl.TrimEnd('/')}/accept-invite?token={raw}";
        var res = await sender.SendAsync(new EmailMessage(user.Email!, user.FullName, user.PreferredLanguage, EmailKind.Invitation,
            await InvitationDataAsync(user, inv, link)));
        if (!res.Success)
        {
            // Throwing here is deliberate: it lets Hangfire retry the job.
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendNotificationAsync(Guid notificationId)
    {
        var row = await uow.Notification.GetAll().AsNoTracking().FirstOrDefaultAsync(x => x.Id == notificationId);
        if (row is null)
        {
            return;
        }
        var user = await users.FindByIdAsync(row.UserId.ToString());
        if (user is null || user.Status != UserStatus.Active)
        {
            return;
        }
        var args = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(row.ArgsJson) ?? [];
        var dedicated = DedicatedKind(row.Type);
        if (dedicated is { } kind)
        {
            var dedicatedResult = await sender.SendAsync(new EmailMessage(user.Email!, user.FullName, user.PreferredLanguage, kind, DedicatedData(row, args, user)));
            if (!dedicatedResult.Success)
            {
                throw new InvalidOperationException("Email provider reported failure");
            }
            return;
        }
        var template = await uow.NotificationTemplate.FindAsync(row.Type);
        var (subject, text) = NotificationText.Build(template, row.Type, args, user.PreferredLanguage);
        var res = await sender.SendAsync(new EmailMessage(user.Email!, user.FullName, user.PreferredLanguage, EmailKind.Notification,
            new Dictionary<string, string> { ["name"] = user.FullName, ["subject"] = subject, ["text"] = text }));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }
    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendPasswordResetAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || user.Status == UserStatus.Locked)
        {
            return;
        }
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var encoded = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(token));
        var link = $"{app.Value.FrontendBaseUrl.TrimEnd('/')}/reset-password?uid={user.Id}&token={encoded}";
        var res = await sender.SendAsync(new EmailMessage(user.Email!, user.FullName, user.PreferredLanguage, EmailKind.PasswordReset,
            new Dictionary<string, string> { ["ten_nguoi_nhan"] = user.FullName, ["email"] = user.Email!, ["han_lien_ket"] = Duration(auth.Value.ResetTokenHours, user.PreferredLanguage), ["link"] = link }));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendEmailChangeAsync(Guid changeId)
    {
        var change = await uow.EmailChange.GetAll().FirstOrDefaultAsync(c => c.Id == changeId);
        if (change is null || change.UsedAt != null || change.SupersededAt != null || change.ExpiresAt <= time.GetUtcNow().UtcDateTime)
        {
            logger.LogInformation("Email change {ChangeId} no longer valid; email skipped", changeId);
            return;
        }
        var user = await users.FindByIdAsync(change.UserId.ToString());
        if (user is null)
        {
            return;
        }
        var raw = invitationTokens.Create(change.Id);
        var link = $"{app.Value.FrontendBaseUrl.TrimEnd('/')}/confirm-email?token={raw}";
        var res = await sender.SendAsync(new EmailMessage(change.NewEmail, user.FullName, user.PreferredLanguage, EmailKind.EmailChange,
            new Dictionary<string, string> { ["ten_nguoi_nhan"] = user.FullName, ["email_moi"] = change.NewEmail, ["email_cu"] = user.Email ?? string.Empty, ["han_lien_ket"] = Duration(auth.Value.EmailChangeHours, user.PreferredLanguage), ["link"] = link }));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendEmailChangeNoticeAsync(Guid changeId)
    {
        var change = await uow.EmailChange.GetAll().AsNoTracking().FirstOrDefaultAsync(c => c.Id == changeId);
        if (change is null)
        {
            return;
        }
        var user = await users.FindByIdAsync(change.UserId.ToString());
        if (user is null || string.IsNullOrEmpty(user.Email))
        {
            return;
        }
        var res = await sender.SendAsync(new EmailMessage(user.Email, user.FullName, user.PreferredLanguage, EmailKind.EmailChangeNotice,
            await ChangeNoticeDataAsync(user, change)));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendAccountLockedAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        var data = new Dictionary<string, string>
        {
            ["ten_nguoi_nhan"] = user.FullName,
            ["email"] = user.Email,
            ["thoi_diem"] = DateText(user.LockedAt ?? time.GetUtcNow().UtcDateTime, user.PreferredLanguage),
        };
        var res = await sender.SendAsync(new EmailMessage(user.Email, user.FullName, user.PreferredLanguage, EmailKind.AccountLocked, data));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    [AutomaticRetry(Attempts = 5, DelaysInSeconds = [30, 120, 600, 1800, 3600])]
    public async Task SendTwoFactorResetAsync(Guid userId, Guid? actorId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || string.IsNullOrEmpty(user.Email) || user.Status == UserStatus.Locked)
        {
            return;
        }

        var actor = string.Empty;
        if (actorId is { } id)
        {
            actor = (await users.FindByIdAsync(id.ToString()))?.FullName ?? string.Empty;
        }

        var data = new Dictionary<string, string>
        {
            ["ten_nguoi_nhan"] = user.FullName,
            ["nguoi_dat_lai"] = actor,
            ["link"] = app.Value.FrontendBaseUrl.TrimEnd('/') + "/login",
        };
        var res = await sender.SendAsync(new EmailMessage(user.Email, user.FullName, user.PreferredLanguage, EmailKind.TwoFactorReset, data));
        if (!res.Success)
        {
            throw new InvalidOperationException("Email provider reported failure");
        }
    }

    private static string DateText(DateTime utc, string language)
    {
        if (string.Equals(language, "en", StringComparison.OrdinalIgnoreCase))
        {
            return utc.ToString("MMM d, yyyy · h:mm tt 'UTC'", System.Globalization.CultureInfo.InvariantCulture);
        }

        return utc.ToString("dd/MM/yyyy · HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture);
    }

    private string Duration(int hours, string language)
    {
        var raw = labels.Find(EmailTemplateRenderer.SystemGroup, "duration.hours")?.Localize(language) ?? "{{n}}";
        return EmailTemplateRenderer.Fill(raw, new Dictionary<string, string> { ["n"] = hours.ToString() });
    }

    private async Task<Dictionary<string, string>> InvitationDataAsync(AppUser user, Invitation inv, string link)
    {
        var inviter = string.Empty;
        if (inv.InvitedBy is { } inviterId)
        {
            inviter = (await users.FindByIdAsync(inviterId.ToString()))?.FullName ?? string.Empty;
        }

        var role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;
        var department = string.Empty;
        if (user.DepartmentId is { } departmentId)
        {
            department = (await uow.Department.GetAll().AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId))?.Name ?? string.Empty;
        }

        var expires = inv.ExpiresAt.ToString("dd/MM/yyyy");
        if (string.Equals(user.PreferredLanguage, "en", StringComparison.OrdinalIgnoreCase))
        {
            expires = inv.ExpiresAt.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }

        return new Dictionary<string, string>
        {
            ["ten_nguoi_nhan"] = user.FullName,
            ["nguoi_moi"] = inviter,
            ["vai_tro"] = role,
            ["phong_ban"] = department,
            ["han_loi_moi"] = expires,
            ["link"] = link,
        };
    }

    private async Task<Dictionary<string, string>> ChangeNoticeDataAsync(AppUser user, EmailChange change)
    {
        var actor = string.Empty;
        if (change.RequestedBy is { } actorId)
        {
            actor = (await users.FindByIdAsync(actorId.ToString()))?.FullName ?? string.Empty;
        }

        return new Dictionary<string, string>
        {
            ["ten_nguoi_nhan"] = user.FullName,
            ["email_moi"] = change.NewEmail,
            ["nguoi_doi"] = actor,
            ["thoi_diem"] = DateText(change.CreatedAt, user.PreferredLanguage),
        };
    }

    private static EmailKind? DedicatedKind(string type)
    {
        switch (type)
        {
            case NotificationTypes.NewDeviceLogin:
                return EmailKind.NewDevice;
            case NotificationTypes.ExportReady:
                return EmailKind.ExportReady;
            case NotificationTypes.Maintenance:
                return EmailKind.Maintenance;
            default:
                return null;
        }
    }

    private Dictionary<string, string> DedicatedData(Notification row, Dictionary<string, string> args, AppUser user)
    {
        var data = new Dictionary<string, string> { ["ten_nguoi_nhan"] = user.FullName };
        args.TryGetValue("device", out var device);
        args.TryGetValue("kind", out var kind);
        args.TryGetValue("rows", out var rows);
        args.TryGetValue("startsAt", out var startsAt);
        args.TryGetValue("endsAt", out var endsAt);
        var language = user.PreferredLanguage;
        var baseUrl = app.Value.FrontendBaseUrl.TrimEnd('/');
        switch (row.Type)
        {
            case NotificationTypes.NewDeviceLogin:
                data["thiet_bi"] = device ?? string.Empty;
                data["vi_tri"] = "—";
                data["dia_chi_ip"] = "—";
                data["thoi_diem"] = DateText(row.CreatedAt, language);
                data["link"] = baseUrl + "/settings/security";
                break;
            case NotificationTypes.ExportReady:
                data["ten_file_xuat"] = kind ?? string.Empty;
                data["so_dong"] = rows ?? string.Empty;
                data["thoi_diem_yeu_cau"] = DateText(row.CreatedAt, language);
                data["bo_loc"] = "—";
                data["dinh_dang"] = "CSV UTF-8";
                data["link"] = baseUrl + (row.Path ?? string.Empty);
                break;
            default:
                data["bat_dau"] = FormatIso(startsAt, language);
                data["du_kien_xong"] = FormatIso(endsAt, language);
                data["pham_vi"] = labels.Find(EmailTemplateRenderer.SystemGroup, "maintenance.scope")?.Localize(language) ?? string.Empty;
                break;
        }

        return data;
    }

    private static string FormatIso(string? iso, string language)
    {
        if (DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var value))
        {
            return DateText(value, language);
        }

        return string.Empty;
    }
}
