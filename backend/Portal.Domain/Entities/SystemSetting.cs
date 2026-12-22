using Portal.Domain.Attributes;
using Portal.Domain.Common;

namespace Portal.Domain.Entities;

/// <summary>One settings group stored as JSON, for example company, security or maintenance.</summary>
public class SystemSetting : IVersioned
{
    [AuditIgnore] public int Version { get; set; } = 1;
    [AuditIgnore] public string? VersionedBy { get; set; }
    [AuditIgnore] public DateTime? VersionedAt { get; set; }

    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = "{}";
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
