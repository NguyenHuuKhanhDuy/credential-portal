using Microsoft.AspNetCore.Identity;
using Portal.Domain.Attributes;
using Portal.Domain.Common;
using Portal.Domain.Enums;

namespace Portal.Domain.Entities;

public class AppUser : IdentityUser<Guid>, IAuditableEntity, IVersioned
{
    [AuditIgnore] public int Version { get; set; } = 1;
    [AuditIgnore] public string? VersionedBy { get; set; }
    [AuditIgnore] public DateTime? VersionedAt { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? AvatarUrl { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Pending;

    /// <summary>Incremented whenever roles/permissions/status change; invalidates the cached permission set.</summary>
    public int PermVersion { get; set; } = 1;

    /// <summary>Deadline to enable 2FA (administrator roles). Null = not required or no deadline yet.</summary>
    public DateTime? TwoFactorRequiredBy { get; set; }
    [AuditIgnore] public DateTime? LastActiveAt { get; set; }

    /// <summary>Why an administrator locked the account, shown to other administrators. Cleared on unlock.</summary>
    public string? LockReason { get; set; }
    public DateTime? LockedAt { get; set; }
    [AuditIgnore] public DateTime? PasswordChangedAt { get; set; }
    [AuditIgnore] public DateTime? TwoFactorEnabledAt { get; set; }

    public string PreferredLanguage { get; set; } = "vi";
    public string Theme { get; set; } = "system";
    public string Density { get; set; } = "comfortable";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public string DateFormat { get; set; } = "locale";

    [AuditIgnore] public string? RecoveryCodesHash { get; set; }

    public ICollection<IdentityUserRole<Guid>> Roles { get; set; } = new List<IdentityUserRole<Guid>>();

    [AuditIgnore] public DateTime CreatedAt { get; set; }
    [AuditIgnore] public string? CreatedBy { get; set; }
    [AuditIgnore] public DateTime? UpdatedAt { get; set; }
    [AuditIgnore] public string? UpdatedBy { get; set; }
}
