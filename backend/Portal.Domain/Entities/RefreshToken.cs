namespace Portal.Domain.Entities;

/// <summary>A refresh token (stored hashed only). Tokens sharing a FamilyId form one login session.</summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public Guid? ReplacedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
    public bool RememberDevice { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceLabel { get; set; }
    public string? DeviceKind { get; set; }
    public string? IpAddress { get; set; }
    public string? Location { get; set; }
}
