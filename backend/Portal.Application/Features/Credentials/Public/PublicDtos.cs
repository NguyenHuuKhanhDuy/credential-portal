using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Public;

public static class PublicStates
{
    public const string Ready = "ready";
    public const string Locked = "locked";
    public const string Unavailable = "unavailable";
}

/// <summary>What the page may show before the partner has passed the check.</summary>
public class PublicLink
{
    public string State { get; set; } = PublicStates.Unavailable;
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>Times on the page are shown in the company's time zone.</summary>
    public string TimeZone { get; set; } = string.Empty;
    public CredentialLinkKind? Kind { get; set; }
    public CredentialAuthMode? AuthMode { get; set; }
    public string? CreatorName { get; set; }
    public string? CreatorDepartment { get; set; }
    public string? Title { get; set; }
    public string? Message { get; set; }
    public string? RecipientName { get; set; }
    public string? MaskedEmail { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int FieldCount { get; set; }
    public int ViewsLeft { get; set; }
    public int LockAfter { get; set; }

    /// <summary>Set when the link needs no check: the visit starts right away.</summary>
    public PublicVisit? Visit { get; set; }
}

public class PublicField
{
    public Guid Id { get; set; }
    public CredentialFieldSpec Spec { get; set; } = new();
    public string? Value { get; set; }
    public string? Passphrase { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public string? Fingerprint { get; set; }
    public string? KeyInfo { get; set; }
}

/// <summary>A visit after the check. The page keeps the session token in memory only.</summary>
public class PublicVisit
{
    public string SessionToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public List<PublicField> Fields { get; set; } = [];
    public int ViewNumber { get; set; }
    public int MaxViews { get; set; }
    public int MaxFileMb { get; set; }
    public List<string> FileExtensions { get; set; } = [];
}

public class CodeSent
{
    public DateTime SentAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int ResendAfterSeconds { get; set; }
    public int CodeMinutes { get; set; }
}

public class VerifyResult
{
    public PublicVisit? Visit { get; set; }

    /// <summary>Tries left before the link locks, after a wrong code.</summary>
    public int? Remaining { get; set; }
}

public class SubmitReceipt
{
    public DateTime ReceivedAt { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public int Count { get; set; }
    public string RecipientName { get; set; } = string.Empty;

    /// <summary>False when the creator turned off the notice, so the page does not claim they were told.</summary>
    public bool OwnerNotified { get; set; }
}

public class PublicFile
{
    public string FileName { get; set; } = string.Empty;
    public string FileBase64 { get; set; } = string.Empty;
}
