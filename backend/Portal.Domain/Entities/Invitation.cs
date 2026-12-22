using Portal.Domain.Attributes;

namespace Portal.Domain.Entities;

public class Invitation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    [AuditIgnore] public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? SupersededAt { get; set; }
    public Guid? InvitedBy { get; set; }
}
