using Portal.Domain.Localization;
using Portal.Domain.Attributes;
using Portal.Domain.Common;

namespace Portal.Domain.Entities;

/// <summary>Group of permissions shown together in the matrix (one per module). Rows are added through migrations.</summary>
public class PermissionGroup
{
    public string Key { get; set; } = string.Empty;
    public LocalizedText Name { get; set; } = new();
    public LocalizedText Description { get; set; } = new();
    public string? Tag { get; set; }
    public LocalizedText? TagLabel { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Quick action offered by the search palette. Rows are added through migrations.</summary>
public class SearchAction
{
    public string Key { get; set; } = string.Empty;
    public LocalizedText Title { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string? PermissionCode { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Subject and body of the email copy of a notification; the body holds {name} placeholders. Rows are added through migrations.</summary>
public class NotificationTemplate
{
    public string Type { get; set; } = string.Empty;
    public LocalizedText Subject { get; set; } = new();
    public LocalizedText Body { get; set; } = new();
}

/// <summary>
/// The editable words of one system email, per language. Layout, links, expiry lines and the footer are produced by the system
/// and are not stored here. Text may use {{ variable }} placeholders and **bold**. Rows are created by migrations.
/// </summary>
public class EmailTemplate : IVersioned
{
    [AuditIgnore] public int Version { get; set; } = 1;
    [AuditIgnore] public string? VersionedBy { get; set; }
    [AuditIgnore] public DateTime? VersionedAt { get; set; }

    public string Key { get; set; } = string.Empty;

    /// <summary>Editable words by field name (subject, preheader, heading, body, buttonLabel, ...), each translated. Which fields a template has is decided by the catalog, so a new field needs no schema change.</summary>
    public Dictionary<string, LocalizedText> Fields { get; set; } = [];

    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string? UpdatedByName { get; set; }
}

/// <summary>The factory text of an email template, used by "restore default". Rows are created by migrations.</summary>
public class EmailTemplateDefault
{
    public string Key { get; set; } = string.Empty;
    public Dictionary<string, LocalizedText> Fields { get; set; } = [];
}

/// <summary>
/// Translated text looked up by group and key, for names that have no table of their own (for example the audit group
/// "audit.entity" with key "AppUser", or "audit.field" with key "AppUser.PreferredLanguage"). Rows are added through migrations.
/// </summary>
public class Label
{
    public string Group { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public LocalizedText Name { get; set; } = new();
}
