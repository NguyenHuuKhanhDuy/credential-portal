using Portal.Domain.Entities;
using Portal.Domain.Localization;

namespace Portal.Application.Features.EmailTemplates;

public static class EmailTemplateLanguages
{
    public static readonly string[] All = ["vi", "en"];

    public static bool IsSupported(string language)
    {
        return All.Contains(language);
    }
}

public static class EmailTemplateMapping
{
    public static EmailTemplateText TextOf(Dictionary<string, LocalizedText> fields, string language)
    {
        var text = new EmailTemplateText();
        foreach (var field in fields)
        {
            text.Fields[field.Key] = Get(field.Value, language);
        }

        return text;
    }

    public static EmailTemplateText TextOf(EmailTemplate row, string language)
    {
        return TextOf(row.Fields, language);
    }

    public static EmailTemplateText TextOf(EmailTemplateDefault row, string language)
    {
        return TextOf(row.Fields, language);
    }

    public static bool IsCustomized(EmailTemplate row, EmailTemplateDefault factory, string language)
    {
        return !SameText(TextOf(row, language), TextOf(factory, language));
    }

    public static bool SameText(EmailTemplateText a, EmailTemplateText b)
    {
        if (a.Fields.Count != b.Fields.Count)
        {
            return false;
        }

        foreach (var pair in a.Fields)
        {
            if (!b.Fields.TryGetValue(pair.Key, out var other) || other != pair.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes the given words into the row for one language. Only fields the template defines are stored.</summary>
    public static void Apply(EmailTemplate row, EmailTemplateDefinition definition, string language, EmailTemplateText text)
    {
        foreach (var field in definition.Fields)
        {
            if (!row.Fields.TryGetValue(field.Name, out var stored))
            {
                stored = new LocalizedText();
                row.Fields[field.Name] = stored;
            }

            stored.Values[language] = text.Get(field.Name);
        }
    }

    /// <summary>Field-level changes for the activity log. The field name carries the language, for example subject_vi.</summary>
    public static List<object> Diff(string language, EmailTemplateText before, EmailTemplateText after)
    {
        var changes = new List<object>();
        var names = before.Fields.Keys.Union(after.Fields.Keys).ToList();
        foreach (var name in names)
        {
            var oldValue = before.Get(name);
            var newValue = after.Get(name);
            if (oldValue == newValue)
            {
                continue;
            }

            changes.Add(new { field = name + "_" + language, old = oldValue, @new = newValue, secret = false });
        }

        return changes;
    }

    private static string Get(LocalizedText text, string language)
    {
        if (text.Values.TryGetValue(language, out var value))
        {
            return value;
        }

        return string.Empty;
    }
}
