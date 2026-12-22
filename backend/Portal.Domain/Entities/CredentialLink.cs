using Portal.Domain.Enums;

namespace Portal.Domain.Entities;

/// <summary>
/// A link given to a partner: either to collect information (request) or to show it (share).
/// Only hashes of the token and the passcode are kept.
/// </summary>
public class CredentialLink
{
    public Guid Id { get; set; }
    public CredentialLinkKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientEmail { get; set; } = string.Empty;
    public CredentialAuthMode AuthMode { get; set; }
    public Guid CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>The token is derived from the id and this nonce, so the link can be copied again later.</summary>
    public string TokenNonce { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;
    public string? PasscodeHash { get; set; }

    /// <summary>Views allowed on a share link; a request link can be sent once.</summary>
    public int MaxViews { get; set; }

    public int ViewsUsed { get; set; }
    public int FailedAttempts { get; set; }
    public int OtpSendCount { get; set; }
    public DateTime? LockedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }
    public DateTime? FirstOpenedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    /// <summary>When received data is due to be deleted; fixed the moment it arrives.</summary>
    public DateTime? PurgeAt { get; set; }

    /// <summary>Set once every value of the link has been deleted.</summary>
    public DateTime? ContentDeletedAt { get; set; }

    public string? ReferenceCode { get; set; }
    public bool NotifyOpened { get; set; }
    public bool NotifySubmitted { get; set; }
    public bool NotifyViewed { get; set; }
    public bool NotifyUsedUp { get; set; }
    public bool NotifyLocked { get; set; }

    /// <summary>Two people on one link must not both use the last view or both submit.</summary>
    public uint RowVersion { get; set; }

    public List<CredentialField> Fields { get; set; } = [];
}

public class CredentialView
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public int Number { get; set; }
    public DateTime At { get; set; }
    public string? IpAddress { get; set; }
    public string? Device { get; set; }
}

public class CredentialOtp
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

/// <summary>A partner who has passed the check. Lives a few minutes.</summary>
public class CredentialSession
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? EndedAt { get; set; }
}

/// <summary>One line of a link's activity. Never holds a value.</summary>
public class CredentialEvent
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public DateTime At { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? ActorName { get; set; }

    /// <summary>Extra words for the line, as a JSON object.</summary>
    public string? Args { get; set; }

    public string? IpAddress { get; set; }
    public string? Device { get; set; }
}

public class CredentialTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CredentialTemplateUsage UsedFor { get; set; }
    public List<CredentialFieldSpec> Fields { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
}

public class CredentialTemplateUse
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public Guid UserId { get; set; }
    public DateTime At { get; set; }
}

/// <summary>A secret kept in the database, encrypted. Only used by the development secret store.</summary>
public class CredentialSecret
{
    public string Name { get; set; } = string.Empty;
    public string Cipher { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
