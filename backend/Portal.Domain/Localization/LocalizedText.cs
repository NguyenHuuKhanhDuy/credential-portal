namespace Portal.Domain.Localization;

/// <summary>
/// Text translated into any number of languages, keyed by language code ("vi", "en", ...).
/// Persisted as a JSON object so a new language needs no schema change.
/// </summary>
public sealed class LocalizedText
{
    public const string DefaultLanguage = "vi";

    public Dictionary<string, string> Values { get; }

    public LocalizedText()
    {
        Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public LocalizedText(IEnumerable<KeyValuePair<string, string>> values)
    {
        Values = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);
    }

    public static LocalizedText Of(params (string Language, string Text)[] values)
    {
        var text = new LocalizedText();
        foreach (var (language, value) in values)
        {
            text.Values[language] = value;
        }
        return text;
    }

    /// <summary>
    /// Returns the text for the language (the current request culture when omitted), falling back to the default
    /// language, then to any available value.
    /// </summary>
    public string Localize(string? language = null)
    {
        var code = (language ?? Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName).Trim();
        var dash = code.IndexOf('-');
        if (dash > 0)
        {
            code = code[..dash];
        }

        if (Values.TryGetValue(code, out var exact))
        {
            return exact;
        }

        if (Values.TryGetValue(DefaultLanguage, out var fallback))
        {
            return fallback;
        }

        return Values.Values.FirstOrDefault() ?? string.Empty;
    }

    public bool SameAs(LocalizedText? other)
    {
        if (other is null || other.Values.Count != Values.Count)
        {
            return false;
        }

        foreach (var pair in Values)
        {
            if (!other.Values.TryGetValue(pair.Key, out var value) || value != pair.Value)
            {
                return false;
            }
        }

        return true;
    }

    public LocalizedText Clone()
    {
        return new LocalizedText(Values);
    }
}
