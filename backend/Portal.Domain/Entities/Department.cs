using Portal.Domain.Attributes;
using Portal.Domain.Common;

namespace Portal.Domain.Entities;

public class Department : IAuditableEntity, IVersioned
{
    [AuditIgnore] public int Version { get; set; } = 1;
    [AuditIgnore] public string? VersionedBy { get; set; }
    [AuditIgnore] public DateTime? VersionedAt { get; set; }

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Short unique code in upper case, for example KD-MN.</summary>
    public string Code { get; set; } = string.Empty;

    public string? Description { get; set; }
    public Guid? ParentId { get; set; }
    public Department? Parent { get; set; }

    /// <summary>User who leads the department. The user is expected to belong to the department or one below it.</summary>
    public Guid? HeadUserId { get; set; }

    /// <summary>Materialized path built from lower-case codes, for example /kd/kd-mn/. Used for subtree queries.</summary>
    [AuditIgnore] public string Path { get; set; } = "/";

    [AuditIgnore] public DateTime CreatedAt { get; set; }
    [AuditIgnore] public string? CreatedBy { get; set; }
    [AuditIgnore] public DateTime? UpdatedAt { get; set; }
    [AuditIgnore] public string? UpdatedBy { get; set; }
}
