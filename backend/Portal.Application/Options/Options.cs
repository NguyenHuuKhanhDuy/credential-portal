namespace Portal.Application.Options;

public class AppOptions
{
    public const string OptionName = "App";
    public string Name { get; set; } = "Portal.Api";
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";

    /// <summary>Address partners open their links on; empty means the same as FrontendBaseUrl.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
    public string DefaultLanguage { get; set; } = "vi";
}

public enum CredentialSecretStore
{
    Database,
    AzureKeyVault,
}

public class CredentialOptions
{
    public const string OptionName = "Credentials";

    /// <summary>Database is for development only and is refused in Production.</summary>
    public CredentialSecretStore SecretStore { get; set; } = CredentialSecretStore.Database;

    public string KeyVaultUri { get; set; } = string.Empty;

    /// <summary>Separate bucket, container or folder for uploaded credential files; empty keeps the one of Storage.</summary>
    public string FileContainer { get; set; } = string.Empty;
}

public class JwtOptions
{
    public const string OptionName = "Jwt";
    public string Issuer { get; set; } = "portal";
    public string Audience { get; set; } = "portal-web";
    /// <summary>HS256 signing key (>= 32 chars). Required; supplied via environment variable/secret store.</summary>
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int ChallengeTokenMinutes { get; set; } = 5;
    public int ClockSkewSeconds { get; set; } = 30;
}

public class EncryptionOptions
{
    public const string OptionName = "Encryption";
    /// <summary>Master key of ISecretCipher (>= 32 chars). Required; supplied via environment variable/secret store. Changing it invalidates what was encrypted before.</summary>
    public string Key { get; set; } = string.Empty;
}

public class AuthOptions
{
    public const string OptionName = "Auth";
    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public int RefreshTokenRememberDays { get; set; } = 30;
    /// <summary>Grace window (seconds) when two requests rotate the same refresh token at once.</summary>
    public int RefreshGraceSeconds { get; set; } = 10;
    public int InvitationDays { get; set; } = 7;
    public int ResetTokenHours { get; set; } = 2;
    public int EmailChangeHours { get; set; } = 24;
    public int TwoFactorMaxAttempts { get; set; } = 5;
    public string CookieName { get; set; } = "refresh_token";
    public string CookiePath { get; set; } = "/auth";
    /// <summary>Frontend and API on different sites: SameSite=None plus mandatory CSRF header.</summary>
    public bool CrossSite { get; set; }
    public string TotpIssuer { get; set; } = "Portal";
    public int TwoFactorGraceDays { get; set; } = 14;
}

public class SeedOptions
{
    public const string OptionName = "Seed";
    public bool Enabled { get; set; } = true;
    public string AdminEmail { get; set; } = "admin@congty.vn";
    public string AdminFullName { get; set; } = "Quản trị viên";
    /// <summary>Initial administrator password. Required when Enabled; supplied via environment variable.</summary>
    public string AdminPassword { get; set; } = string.Empty;
}

public enum EmailProvider
{
    /// <summary>Nothing is sent; the message is only logged.</summary>
    Logging,
    Smtp,
    Resend,
    SendGrid,
    Mailgun,
    Brevo,
    Postmark
}

public class EmailOptions
{
    public const string OptionName = "Email";

    /// <summary>Which provider sends mail. Switch it here (or with the environment variable Email__Provider); the matching section below must be filled in.</summary>
    public EmailProvider Provider { get; set; } = EmailProvider.Logging;
    public string From { get; set; } = "no-reply@congty.vn";
    public string? FromName { get; set; }

    /// <summary>Where replies go (when set). A message can override it.</summary>
    public string? ReplyTo { get; set; }

    /// <summary>Addresses that get a copy of every mail (for example an archive mailbox). Added as Bcc, so other recipients do not see them.</summary>
    public List<string> AlwaysBcc { get; set; } = [];

    /// <summary>Testing only, when no email provider exists: prints links to the log.</summary>
    public bool LogLinks { get; set; }

    public SmtpProviderOptions Smtp { get; set; } = new();
    public ApiKeyProviderOptions Resend { get; set; } = new();
    public ApiKeyProviderOptions SendGrid { get; set; } = new();
    public ApiKeyProviderOptions Brevo { get; set; } = new();
    public ApiKeyProviderOptions Postmark { get; set; } = new();
    public MailgunProviderOptions Mailgun { get; set; } = new();

    /// <summary>True once a real provider is chosen; the dashboard setup card reads it.</summary>
    public bool IsConfigured
    {
        get
        {
            return Provider != EmailProvider.Logging;
        }
    }
}

public class SmtpProviderOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;

    /// <summary>"starttls" (default) or "ssl".</summary>
    public string Encryption { get; set; } = "starttls";
    public string? Username { get; set; }
    public string? Password { get; set; }
}

/// <summary>Providers that need a single secret: Resend (API key), SendGrid (API key), Brevo (API key), Postmark (server token).</summary>
public class ApiKeyProviderOptions
{
    public string? ApiKey { get; set; }
}

public class MailgunProviderOptions
{
    public string? ApiKey { get; set; }
    public string? Domain { get; set; }

    /// <summary>Use https://api.eu.mailgun.net for the EU region.</summary>
    public string BaseUrl { get; set; } = "https://api.mailgun.net";
}

public enum StorageProvider
{
    /// <summary>A folder on the server.</summary>
    Local,
    /// <summary>Amazon S3 or a compatible service (Cloudflare R2, MinIO, DigitalOcean Spaces, Google Cloud Storage).</summary>
    S3,
    AzureBlob
}

public class StorageOptions
{
    public const string OptionName = "Storage";

    /// <summary>Which provider keeps uploaded files. Switch it here (or with Storage__Provider); the matching section below must be filled in.</summary>
    public StorageProvider Provider { get; set; } = StorageProvider.Local;
    public LocalStorageOptions Local { get; set; } = new();
    public S3ProviderOptions S3 { get; set; } = new();
    public AzureBlobProviderOptions Azure { get; set; } = new();
}

public class LocalStorageOptions
{
    /// <summary>Absolute, or relative to the application folder.</summary>
    public string Path { get; set; } = "App_Data/files";
}

public class S3ProviderOptions
{
    public string? Bucket { get; set; }

    /// <summary>Amazon region, for example ap-southeast-1. R2 uses "auto".</summary>
    public string? Region { get; set; }

    /// <summary>Only for compatible services, for example https://{account}.r2.cloudflarestorage.com. Empty means Amazon.</summary>
    public string? ServiceUrl { get; set; }

    /// <summary>Both keys empty means the machine's own identity (IAM role).</summary>
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }

    /// <summary>True for MinIO and other services without a host name per bucket.</summary>
    public bool ForcePathStyle { get; set; }
}

public class AzureBlobProviderOptions
{
    public string? ConnectionString { get; set; }
    public string? Container { get; set; }
}

public class SwaggerOptions
{
    public const string OptionName = "Swagger";
    public bool Enabled { get; set; } = true;
}

public class DatabaseOptions
{
    public const string OptionName = "Database";
    public bool MigrateOnStartup { get; set; } = true;
}

public class MaintenanceOptions
{
    public const string OptionName = "Maintenance";
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public string? Message { get; set; }
    /// <summary>How many hours before the window the notice is shown.</summary>
    public int NoticeHours { get; set; } = 24;
}

/// <summary>Settings of the background jobs. Each job has its own property here and its own section under "Jobs".</summary>
public class JobsOptions
{
    public const string OptionName = "Jobs";
    public CleanupJobOptions Cleanup { get; set; } = new();
    public ExportJobOptions Export { get; set; } = new();
}

public class ExportJobOptions
{
    /// <summary>Up to this many rows the file is returned at once; more rows are prepared in the background.</summary>
    public int SyncRowLimit { get; set; } = 5000;
    /// <summary>Hours a prepared file can be downloaded.</summary>
    public int LinkHours { get; set; } = 24;
    /// <summary>Used only to estimate how long a background export takes.</summary>
    public int RowsPerSecond { get; set; } = 400;
}

public class CleanupJobOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Cron expression (UTC) of the daily cleanup job.</summary>
    public string Cron { get; set; } = "0 3 * * *";
    /// <summary>Audit entries older than this many days are deleted. 0 keeps them forever.</summary>
    public int AuditLogRetentionDays { get; set; } = 365;
    /// <summary>Refresh tokens are deleted this many days after they expired or were revoked. 0 keeps them forever.</summary>
    /// <summary>Notifications older than this are removed, read or not. 0 keeps them.</summary>
    public int NotificationRetentionDays { get; set; } = 90;
    public int RefreshTokenRetentionDays { get; set; } = 30;
    public int BatchSize { get; set; } = 5000;
}
