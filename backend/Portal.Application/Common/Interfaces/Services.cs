using Portal.Application.Common;
using BuildingBlocks.Models;
using Portal.Application.Features.EmailTemplates;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string DisplayName { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? TraceId { get; }
    bool IsAuthenticated { get; }
    Guid? SessionId { get; }
    int? PermVersionInToken { get; }
}

public record AccessToken(string Value, DateTime ExpiresAt);

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(AppUser user, IReadOnlyList<string> roles, Guid sessionId, bool staffOnly);
    string CreateTwoFactorChallenge(Guid userId, bool remember);
    (Guid UserId, bool Remember)? ReadTwoFactorChallenge(string token);
}

public record IssuedRefreshToken(string RawToken, RefreshToken Entity);

public interface IRefreshTokenService
{
    Task<IssuedRefreshToken> IssueNewSessionAsync(AppUser user, bool remember, CancellationToken ct = default);

    /// <summary>Rotates the token. Reusing an old token outside the grace window revokes the whole family.</summary>
    Task<RotateResult> RotateAsync(string rawToken, CancellationToken ct = default);

    Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken ct = default);
    Task RevokeAllForUserAsync(Guid userId, string reason, CancellationToken ct = default);
    Task<RefreshToken?> FindByRawAsync(string rawToken, CancellationToken ct = default);
}

public record RotateResult(bool Ok, IssuedRefreshToken? Token, AppUser? User, string? FailureReason);

public record EffectivePermissions(IReadOnlySet<string> Codes, IReadOnlyDictionary<string, PermissionScope> Scopes, IReadOnlyList<string> Roles);

public interface IPermissionService
{
    Task<EffectivePermissions> GetAsync(Guid userId, CancellationToken ct = default);
    Task<bool> HasAsync(Guid userId, string code, CancellationToken ct = default);
    Task<PermissionScope?> GetScopeAsync(Guid userId, string code, CancellationToken ct = default);
}

public interface IPermissionVersionService
{
    /// <summary>Bumps perm_version for the affected users and clears their cached permissions.</summary>
    Task BumpAsync(IEnumerable<Guid> userIds, CancellationToken ct = default);
    Task<int> GetCurrentAsync(Guid userId, CancellationToken ct = default);
}

public interface IAuditWriter
{
    Task WriteAsync(AuditAction action, string entityType, string? entityId, string summary, object? details = null, Guid? actorId = null, string? actorName = null, CancellationToken ct = default);
}

public record EmailAddress(string Address, string? Name = null);

/// <summary>One mail. "To" is the main recipient; the optional lists add more recipients, copies and a reply address. Defaults from Email:* are merged in by the sender.</summary>
public record EmailMessage(
    string To,
    string ToName,
    string Language,
    EmailKind Kind,
    IReadOnlyDictionary<string, string> Data,
    RenderedEmail? Prerendered = null,
    IReadOnlyList<EmailAddress>? AlsoTo = null,
    IReadOnlyList<EmailAddress>? Cc = null,
    IReadOnlyList<EmailAddress>? Bcc = null,
    EmailAddress? ReplyTo = null,
    bool SkipAutoBcc = false);
public enum EmailKind { Invitation, PasswordReset, Notification, EmailChange, EmailChangeNotice, TwoFactorReset, NewDevice, AccountLocked, ExportReady, Maintenance, CredentialCode }
public record RenderedEmail(string Subject, string HtmlBody, string TextBody);

public interface IEmailTemplateRenderer
{
    Task<RenderedEmail> RenderAsync(EmailKind kind, string language, IReadOnlyDictionary<string, string> data, CancellationToken ct = default);

    /// <summary>Renders the draft text with the sample data, as sent by "send me a test". The subject gets a test prefix.</summary>
    Task<RenderedEmail> RenderDraftAsync(string key, string language, EmailTemplateText draft, CancellationToken ct = default);

    /// <summary>Everything a screen needs to preview a template: sample values and the system-made parts, in the language.</summary>
    Task<EmailPreviewData> GetPreviewDataAsync(string key, string language, CancellationToken ct = default);

    /// <summary>Checks placeholders and length limits. An empty list means the text can be saved.</summary>
    IReadOnlyList<EmailTemplateIssue> Validate(string key, EmailTemplateText text);
}

public interface IEmailSender
{
    Task<BaseResponse> SendAsync(EmailMessage message, CancellationToken ct = default);
}

/// <summary>Enqueues email jobs. Job arguments contain only ids; raw tokens are never stored in the queue.</summary>
public interface IEmailJobScheduler
{
    void EnqueueInvitation(Guid userId, Guid invitationId);
    void EnqueuePasswordReset(Guid userId);
    void EnqueueNotification(Guid notificationId);

    /// <summary>Confirmation link sent to the new address.</summary>
    void EnqueueEmailChange(Guid changeId);

    /// <summary>Heads-up sent to the old address when a change is requested.</summary>
    void EnqueueEmailChangeNotice(Guid changeId);

    /// <summary>Tells the person their account was locked. The reason is never included.</summary>
    void EnqueueAccountLocked(Guid userId);

    /// <summary>Tells the person an admin reset their two-factor authentication.</summary>
    void EnqueueTwoFactorReset(Guid userId, Guid? actorId);
}

/// <summary>The invitation token is derived from the invitation id (HMAC), so it can be rebuilt at send time without storing the raw value.</summary>
public interface IInvitationTokenService
{
    string Create(Guid invitationId);
    string Hash(string rawToken);
}


public interface ISettingsService
{
    Task<T> GetAsync<T>(string key, CancellationToken ct = default) where T : class, new();

    /// <summary>Saves the group and returns the value it had before. Throws DbUpdateConcurrencyException when expectedVersion is old.</summary>
    Task<T> SaveAsync<T>(string key, T value, CancellationToken ct = default, int? expectedVersion = null) where T : class, new();

    /// <summary>Version of the group and who changed it last; version 0 when it was never saved.</summary>
    Task<RecordStamp> GetStampAsync(string key, CancellationToken ct = default);
}

public interface IUserNotifier
{
    /// <summary>
    /// Creates notifications for everyone who may receive the type (holders of its permission, or all active users), except the actor,
    /// and queues the email for people who chose it. onlyUsers narrows the audience to specific people.
    /// </summary>
    Task PublishAsync(string type, IReadOnlyDictionary<string, string> args, string? path, Guid? actorId, IReadOnlyCollection<Guid>? onlyUsers = null, CancellationToken ct = default);
}

/// <summary>Starts the preparation of a large export in the background.</summary>
public interface IExportJobScheduler
{
    void EnqueueUsers(Guid actorId, Portal.Application.Common.Services.UserExportFilter filter);
    void EnqueueAudit(Guid actorId, Portal.Application.Common.Services.AuditExportFilter filter);
}
