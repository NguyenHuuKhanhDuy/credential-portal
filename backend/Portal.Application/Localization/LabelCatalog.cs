using System.Text;
using Portal.Domain.Entities;
using Portal.Domain.Localization;

namespace Portal.Application.Localization;

/// <summary>
/// Translated names looked up by group and key. The rows live in the labels table (added through migrations) and are
/// loaded once at startup, so reading a label never touches the database. Add a group by inserting rows and calling
/// <see cref="Find"/> or <see cref="Localize"/>; add an extension method like <see cref="AuditLabelExtensions"/> when a group needs a fallback.
/// </summary>
public class LabelCatalog
{
    private volatile Dictionary<(string Group, string Key), LocalizedText> _labels = new();

    public void Load(IEnumerable<Label> rows)
    {
        _labels = rows.ToDictionary(r => (r.Group, r.Key), r => r.Name);
    }

    public LocalizedText? Find(string group, string key)
    {
        return _labels.GetValueOrDefault((group, key));
    }

    /// <summary>The label in the current request language, or null when there is no row.</summary>
    public string? Localize(string group, string key)
    {
        return Find(group, key)?.Localize();
    }
}

public static class LabelGroups
{
    public const string AuditEntity = "audit.entity";
    public const string AuditField = "audit.field";
}

public static class AuditLabelExtensions
{
    /// <summary>Readable name of an audited type; without a row, the type name split into words.</summary>
    public static string AuditEntity(this LabelCatalog labels, string entityType)
    {
        return labels.Localize(LabelGroups.AuditEntity, entityType) ?? Humanize(entityType) ?? entityType;
    }

    /// <summary>Readable name of an audited field; without a row, a PascalCase name split into words, otherwise null.</summary>
    public static string? AuditField(this LabelCatalog labels, string entityType, string field)
    {
        return labels.Localize(LabelGroups.AuditField, entityType + "." + field) ?? Humanize(field);
    }

    private static string? Humanize(string name)
    {
        if (name.Length == 0 || !char.IsUpper(name[0]))
        {
            return null;
        }

        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
            {
                text.Append(' ');
                text.Append(char.ToLowerInvariant(name[i]));
            }
            else
            {
                text.Append(name[i]);
            }
        }

        return text.ToString();
    }
}
