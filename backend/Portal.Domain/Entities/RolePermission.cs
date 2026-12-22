using Portal.Domain.Common;
using Portal.Domain.Enums;
using Portal.Domain.Attributes;

namespace Portal.Domain.Entities;

public class RolePermission : IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid RoleId { get; set; }
    public AppRole? Role { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
    public PermissionScope? Scope { get; set; }

    [AuditIgnore] public DateTime CreatedAt { get; set; }
    [AuditIgnore] public string? CreatedBy { get; set; }
    [AuditIgnore] public DateTime? UpdatedAt { get; set; }
    [AuditIgnore] public string? UpdatedBy { get; set; }
}
