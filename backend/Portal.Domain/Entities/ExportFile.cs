using Portal.Domain.Attributes;

namespace Portal.Domain.Entities;

/// <summary>A finished CSV export prepared in the background. Only its owner can download it, until it expires.</summary>
public class ExportFile
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int Rows { get; set; }
    [AuditIgnore] public byte[] Content { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
