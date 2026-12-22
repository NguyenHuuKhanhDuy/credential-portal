using Portal.Domain.Enums;

namespace Portal.Application.Permissions;

/// <summary>In-memory view of a permission row. MenuKey ties it to a menu: the matrix section is named after that menu.</summary>
public record PermissionDefinition(
    string Code,
    string MenuKey,
    bool Sensitive = false,
    bool SupportsScope = false,
    PermissionScope MaxScope = PermissionScope.Company,
    bool Irreversible = false);

public record PermissionGroupDefinition(string Key, string? Tag, IReadOnlyList<PermissionDefinition> Permissions);
