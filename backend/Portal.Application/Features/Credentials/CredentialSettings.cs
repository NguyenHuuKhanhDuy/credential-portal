using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials;

/// <summary>Defaults and limits for every link, stored as the "credentials" settings group.</summary>
public class CredentialSettings
{
    public CredentialAuthMode DefaultAuth { get; set; } = CredentialAuthMode.Otp;
    public int DefaultExpiryDays { get; set; } = 7;
    public int MaxExpiryDays { get; set; } = 30;
    public int DefaultViews { get; set; } = 1;
    public int MaxViews { get; set; } = 5;
    public int LockAfter { get; set; } = 5;
    public int CodeMinutes { get; set; } = 10;
    public int RevealSeconds { get; set; } = 30;
    public int RetentionDays { get; set; } = 90;
    public int MaxFileMb { get; set; } = 10;
    public List<string> FileExtensions { get; set; } = [".pem", ".pfx", ".p12", ".json", ".txt"];
}

public static class CredentialLimits
{
    public static readonly int[] DefaultExpiryDays = [1, 3, 7, 14];
    public static readonly int[] MaxExpiryDays = [7, 14, 30];
    public static readonly int[] LockAfter = [3, 5, 10];
    public static readonly int[] CodeMinutes = [5, 10, 15];
    public static readonly int[] RevealSeconds = [15, 30, 60];
    public static readonly int[] RetentionDays = [30, 90, 180, 365];

    public const int MaxViewsCeiling = 20;
    public const int MaxFileMbCeiling = 25;
    public const int DefaultDecimalPlaces = 2;
    public const int MaxDecimalPlaces = 6;
    public const int MaxPassphraseLength = 512;

    /// <summary>What numeric(28,6) can hold.</summary>
    public const decimal NumberCeiling = 10_000_000_000_000_000_000_000m;
    public const int MaxFields = 30;
    public const int MaxFilesPerLink = 5;
    public const int ResendAfterSeconds = 60;
    public const int MaxCodesSent = 5;
    public const int RequestSessionMinutes = 30;
    public const int ShareSessionMinutes = 15;
    public const int MaxRevealFailures = 5;
    public const int RevealBlockMinutes = 15;
}
