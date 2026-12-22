using Portal.Domain.Enums;

namespace Portal.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = "system";
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    /// <summary>JSON: [{ "field": "...", "old": "...", "new": "..." }]</summary>
    public string? Changes { get; set; }
    public string? Summary { get; set; }
    public string? TraceId { get; set; }
    public string? IpAddress { get; set; }
    public string? DeviceLabel { get; set; }
    public Guid? SessionId { get; set; }
}
