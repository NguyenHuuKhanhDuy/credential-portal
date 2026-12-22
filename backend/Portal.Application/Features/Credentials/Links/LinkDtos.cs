using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Links;

public class LinkListItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientEmail { get; set; } = string.Empty;
    public Guid CreatedById { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string? CreatedByAvatar { get; set; }
    public string Status { get; set; } = string.Empty;
    public CredentialAuthMode AuthMode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    /// <summary>When the link stopped working; empty while a partner can still use it.</summary>
    public DateTime? ClosedAt { get; set; }

    public int MaxViews { get; set; }
    public int ViewsUsed { get; set; }
    public bool ContentDeleted { get; set; }

    /// <summary>The signed-in person may revoke, extend and unlock this link.</summary>
    public bool CanManage { get; set; }
}

public class LinkCounts
{
    public int All { get; set; }

    /// <summary>Request links still waiting for the partner; share links still usable.</summary>
    public int Open { get; set; }

    public int Received { get; set; }
    public int Closed { get; set; }
    public List<LinkCreator> Creators { get; set; } = [];
}

public class LinkCreator
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class LinkFieldDto
{
    public Guid Id { get; set; }
    public CredentialFieldSpec Spec { get; set; } = new();
    public bool HasValue { get; set; }

    /// <summary>Only for values that are not secret.</summary>
    public string? Value { get; set; }

    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public string? Fingerprint { get; set; }
    public string? KeyInfo { get; set; }
}

public class LinkEventDto
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? ActorName { get; set; }
    public Dictionary<string, string> Args { get; set; } = [];
    public string? IpAddress { get; set; }
    public string? Device { get; set; }
}

public class LinkViewDto
{
    public int Number { get; set; }
    public DateTime At { get; set; }
    public string? IpAddress { get; set; }
    public string? Device { get; set; }
}

public class LinkDetail : LinkListItem
{
    public string? Message { get; set; }
    public DateTime? FirstOpenedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? PurgeAt { get; set; }
    public DateTime? ContentDeletedAt { get; set; }
    public DateTime? LockedAt { get; set; }

    /// <summary>Wrong codes entered since the last right one or the last unlock.</summary>
    public int FailedAttempts { get; set; }

    public string? RevokeReason { get; set; }
    public string? ReferenceCode { get; set; }
    public LinkNotify Notify { get; set; } = new();
    public bool CanReveal { get; set; }
    public List<LinkFieldDto> Fields { get; set; } = [];
    public List<LinkViewDto> Views { get; set; } = [];
    public List<LinkEventDto> Events { get; set; } = [];
}

public class LinkNotify
{
    public bool Opened { get; set; }
    public bool Submitted { get; set; } = true;
    public bool Viewed { get; set; } = true;
    public bool UsedUp { get; set; } = true;
    public bool Locked { get; set; } = true;
}

public class CreateLinkBody
{
    public string Title { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientEmail { get; set; } = string.Empty;
    public CredentialAuthMode AuthMode { get; set; } = CredentialAuthMode.Otp;
    public DateTime ExpiresAt { get; set; }

    /// <summary>Share links only.</summary>
    public int MaxViews { get; set; } = 1;

    public LinkNotify Notify { get; set; } = new();
    public List<CredentialFieldSpec> Fields { get; set; } = [];

    /// <summary>Share links only: what to show the partner.</summary>
    public List<FieldInput> Values { get; set; } = [];

    public Guid? TemplateId { get; set; }

    /// <summary>Also keep the fields as a template, under this name.</summary>
    public string? SaveAsTemplate { get; set; }
}

public class CreatedLink
{
    public Guid Id { get; set; }
    public string Url { get; set; } = string.Empty;

    /// <summary>Shown this one time; only its hash is kept.</summary>
    public string? Passcode { get; set; }

    public DateTime ExpiresAt { get; set; }
}
