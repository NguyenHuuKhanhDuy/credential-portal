using Portal.Domain.Enums;
using Portal.Domain.Localization;

namespace Portal.Domain.Entities;

/// <summary>Permission declared by modules (IPermissionProvider) and synced into the database at startup. The primary key is the permission code; RolePermission references it by foreign key.</summary>
public class Permission
{
    public string Code { get; set; } = string.Empty;
    public string GroupKey { get; set; } = string.Empty;
    /// <summary>Key of the menu this permission belongs to; the matrix section is named after that menu.</summary>
    public string MenuKey { get; set; } = string.Empty;
    public LocalizedText Title { get; set; } = new();
    public LocalizedText Description { get; set; } = new();
    public bool Sensitive { get; set; }
    public bool Irreversible { get; set; }
    public bool SupportsScope { get; set; }
    public PermissionScope MaxScope { get; set; } = PermissionScope.Company;
    public int SortOrder { get; set; }
}
