using Portal.Domain.Attributes;

namespace Portal.Domain.Common;

public interface IAuditableEntity
{
    [AuditIgnore] DateTime CreatedAt { get; set; }
    [AuditIgnore] string? CreatedBy { get; set; }
    [AuditIgnore] DateTime? UpdatedAt { get; set; }
    [AuditIgnore] string? UpdatedBy { get; set; }
}
