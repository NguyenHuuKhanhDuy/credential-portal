using Microsoft.AspNetCore.Identity;
using Portal.Domain.Attributes;
using Portal.Domain.Common;

namespace Portal.Domain.Entities;

public class AppRole : IdentityRole<Guid>, IAuditableEntity, IVersioned
{
    [AuditIgnore] public int Version { get; set; } = 1;
    [AuditIgnore] public string? VersionedBy { get; set; }
    [AuditIgnore] public DateTime? VersionedAt { get; set; }

    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    /// <summary>Where the role can be used: "both" (admin and staff sites) or "staff" (staff site only).</summary>
    public string? Audience { get; set; }

    /// <summary>Role given to newly invited users who were not assigned one explicitly. At most one role is the default.</summary>
    public bool IsDefault { get; set; }

    public string Mark { get; set; } = string.Empty;
    public int Tint { get; set; } = 1;

    /// <summary>Roles with administrative rights require 2FA.</summary>
    public bool RequiresTwoFactor { get; set; }

    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();

    [AuditIgnore] public DateTime CreatedAt { get; set; }
    [AuditIgnore] public string? CreatedBy { get; set; }
    [AuditIgnore] public DateTime? UpdatedAt { get; set; }
    [AuditIgnore] public string? UpdatedBy { get; set; }
}
