namespace Portal.Application.Features.Settings;

public static class SettingsKeys
{
    public const string Company = "company";
    public const string Security = "security";
    public const string Maintenance = "maintenance";
    public const string Credentials = "credentials";
}

public class CompanySettings
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Square logo as a data URL; empty means the first letter of the name is used.</summary>
    public string? Logo { get; set; }

    public string DefaultLanguage { get; set; } = "vi";
    public List<string> EnabledLanguages { get; set; } = ["vi", "en"];
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
}

public class SecuritySettings
{
    public int PasswordMinLength { get; set; } = 12;
    public bool RequireMixedCase { get; set; } = true;
    public bool BlockReuse { get; set; } = true;
    public bool BlockLeaked { get; set; } = true;
    public int TwoFactorGraceDays { get; set; } = 7;
    public int IdleSignOutMinutes { get; set; } = 120;
}

public class MaintenanceSettings
{
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public string? Message { get; set; }
    public int NoticeHours { get; set; } = 24;
    public bool EmailOnNotice { get; set; } = true;

    /// <summary>Users with a system role (administrators) can still sign in during the window.</summary>
    public bool ExemptSystemRoles { get; set; } = true;
}

public static class MaintenanceRules
{
    public static bool IsActive(MaintenanceSettings s, DateTime utcNow)
    {
        return s.StartsAt is { } starts && s.EndsAt is { } ends && utcNow >= Utc(starts) && utcNow < Utc(ends);
    }

    /// <summary>True from the notice start until the window ends.</summary>
    public static bool IsNoticeVisible(MaintenanceSettings s, DateTime utcNow)
    {
        return s.StartsAt is { } starts && s.EndsAt is { } ends && utcNow >= Utc(starts).AddHours(-s.NoticeHours) && utcNow < Utc(ends);
    }

    private static DateTime Utc(DateTime value)
    {
        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
