using Portal.Domain.Localization;

namespace Portal.Domain.Entities;

/// <summary>Navigation item (sidebar). PermissionCode = null means every signed-in user sees it; otherwise only holders of that permission receive it from GET /me/menu.</summary>
public class Menu
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public Menu? Parent { get; set; }
    public string? SectionKey { get; set; }
    public LocalizedText Title { get; set; } = new();
    public string? Icon { get; set; }
    public string? Path { get; set; }
    public string? PermissionCode { get; set; }
    public Permission? Permission { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
