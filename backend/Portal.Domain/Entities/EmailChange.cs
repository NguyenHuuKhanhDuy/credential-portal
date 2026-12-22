using Portal.Domain.Attributes;

namespace Portal.Domain.Entities;

/// <summary>A pending change of the sign-in email. It only takes effect once the owner of the new address confirms the link.</summary>
public class EmailChange
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string NewEmail { get; set; } = string.Empty;
    [AuditIgnore] public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    /// <summary>Set when the request is resent, cancelled or replaced by a newer one.</summary>
    public DateTime? SupersededAt { get; set; }
    public Guid? RequestedBy { get; set; }
}
