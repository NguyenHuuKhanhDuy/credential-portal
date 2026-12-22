using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Portal.Domain.Localization;

namespace Portal.Infrastructure.Persistence.Converters;

/// <summary>
/// Stores LocalizedText as {"vi": "...", "en": "..."}. Each value is URL-encoded so quotes, line breaks
/// and unusual characters can never corrupt the JSON document or be mangled on the way back.
/// </summary>
public class LocalizedTextConverter : ValueConverter<LocalizedText, string>
{
    public LocalizedTextConverter()
        : base(text => Serialize(text), json => Deserialize(json))
    {
    }

    public static string Serialize(LocalizedText text)
    {
        var encoded = new Dictionary<string, string>();
        foreach (var pair in text.Values)
        {
            encoded[pair.Key] = Uri.EscapeDataString(pair.Value);
        }

        return JsonSerializer.Serialize(encoded);
    }

    public static LocalizedText Deserialize(string json)
    {
        var result = new LocalizedText();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        if (raw is null)
        {
            return result;
        }

        foreach (var pair in raw)
        {
            result.Values[pair.Key] = Uri.UnescapeDataString(pair.Value ?? string.Empty);
        }

        return result;
    }
}

public class LocalizedTextComparer : ValueComparer<LocalizedText>
{
    public LocalizedTextComparer()
        : base((a, b) => a != null && a.SameAs(b) || a == null && b == null, text => text.Values.Count, text => text.Clone())
    {
    }
}

/// <summary>Stores a set of named LocalizedText values as one jsonb document: {"subject": {"vi": "...", "en": "..."}, ...}.</summary>
public class LocalizedFieldsConverter : ValueConverter<Dictionary<string, LocalizedText>, string>
{
    public LocalizedFieldsConverter()
        : base(fields => Serialize(fields), json => Deserialize(json))
    {
    }

    public static string Serialize(Dictionary<string, LocalizedText> fields)
    {
        var document = new Dictionary<string, Dictionary<string, string>>();
        foreach (var field in fields)
        {
            var encoded = new Dictionary<string, string>();
            foreach (var pair in field.Value.Values)
            {
                encoded[pair.Key] = Uri.EscapeDataString(pair.Value);
            }

            document[field.Key] = encoded;
        }

        return JsonSerializer.Serialize(document);
    }

    public static Dictionary<string, LocalizedText> Deserialize(string json)
    {
        var result = new Dictionary<string, LocalizedText>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        var raw = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json);
        if (raw is null)
        {
            return result;
        }

        foreach (var field in raw)
        {
            var text = new LocalizedText();
            foreach (var pair in field.Value)
            {
                text.Values[pair.Key] = Uri.UnescapeDataString(pair.Value ?? string.Empty);
            }

            result[field.Key] = text;
        }

        return result;
    }
}

public class LocalizedFieldsComparer : ValueComparer<Dictionary<string, LocalizedText>>
{
    public LocalizedFieldsComparer()
        : base((a, b) => SameAs(a, b), fields => fields.Count, fields => Clone(fields))
    {
    }

    private static bool SameAs(Dictionary<string, LocalizedText>? a, Dictionary<string, LocalizedText>? b)
    {
        if (a is null || b is null)
        {
            return a is null && b is null;
        }

        if (a.Count != b.Count)
        {
            return false;
        }

        foreach (var pair in a)
        {
            if (!b.TryGetValue(pair.Key, out var other) || !pair.Value.SameAs(other))
            {
                return false;
            }
        }

        return true;
    }

    private static Dictionary<string, LocalizedText> Clone(Dictionary<string, LocalizedText> fields)
    {
        var copy = new Dictionary<string, LocalizedText>();
        foreach (var pair in fields)
        {
            copy[pair.Key] = pair.Value.Clone();
        }

        return copy;
    }
}
