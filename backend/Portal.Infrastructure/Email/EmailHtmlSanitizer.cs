using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Ganss.Xss;

namespace Portal.Infrastructure.Email;

/// <summary>
/// Last filter before an email leaves the system: only the tags, attributes, link schemes and CSS properties on the
/// allowlists survive, whatever the stored HTML contains.
/// </summary>
public static partial class EmailHtmlSanitizer
{
    private static readonly string[] Tags =
    [
        "table", "thead", "tbody", "tfoot", "tr", "td", "th", "caption", "colgroup", "col",
        "div", "span", "p", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "center", "font",
        "a", "strong", "b", "em", "i", "u", "s", "small", "sub", "sup", "code", "pre", "blockquote", "ul", "ol", "li",
    ];

    private static readonly string[] Attributes =
    [
        "style", "align", "valign", "width", "height", "bgcolor", "border", "cellpadding", "cellspacing", "colspan", "rowspan",
        "role", "href", "title", "dir", "lang", "color", "face", "size", "nowrap",
    ];

    private static readonly string[] Schemes = ["https", "http", "mailto"];

    private static readonly string[] CssProperties =
    [
        "color", "background", "background-color", "font", "font-family", "font-size", "font-weight", "font-style", "line-height",
        "text-align", "text-decoration", "text-transform", "letter-spacing", "white-space", "word-break", "vertical-align",
        "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
        "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
        "border", "border-top", "border-right", "border-bottom", "border-left", "border-color", "border-style", "border-width",
        "border-radius", "border-collapse", "border-spacing", "width", "height", "max-width", "min-width", "max-height", "min-height",
        "display", "overflow", "opacity",
    ];

    public static string Sanitize(string html)
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedClasses.Clear();
        foreach (var tag in Tags)
        {
            sanitizer.AllowedTags.Add(tag);
        }

        foreach (var attribute in Attributes)
        {
            sanitizer.AllowedAttributes.Add(attribute);
        }

        foreach (var scheme in Schemes)
        {
            sanitizer.AllowedSchemes.Add(scheme);
        }

        foreach (var property in CssProperties)
        {
            sanitizer.AllowedCssProperties.Add(property);
        }

        return sanitizer.Sanitize(html);
    }

    /// <summary>Wraps sanitised HTML in a minimal document, with the preheader as hidden preview text.</summary>
    public static string Document(string preheader, string sanitizedBody)
    {
        var builder = new StringBuilder();
        builder.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head><body style=\"margin:0;padding:0;font-family:Arial,Helvetica,sans-serif;\">");
        if (!string.IsNullOrWhiteSpace(preheader))
        {
            builder.Append("<div style=\"display:none;max-height:0;overflow:hidden;opacity:0;\">").Append(WebUtility.HtmlEncode(preheader)).Append("</div>");
        }

        builder.Append(sanitizedBody).Append("</body></html>");
        return builder.ToString();
    }

    /// <summary>The plain-text alternative: block ends become line breaks, links keep their address, everything else is stripped.</summary>
    public static string ToText(string sanitizedBody)
    {
        var text = AnchorPattern().Replace(sanitizedBody, m => m.Groups[2].Value + " (" + WebUtility.HtmlDecode(m.Groups[1].Value) + ")");
        text = BreakPattern().Replace(text, "\n");
        text = TagPattern().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = LeadingSpace().Replace(text, "\n");
        text = BlankLines().Replace(text, "\n\n");
        return text.Trim() + "\n";
    }

    [GeneratedRegex(@"<a\b[^>]*?href=""([^""]*)""[^>]*>(.*?)</a>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex AnchorPattern();

    [GeneratedRegex(@"<br\s*/?>|</(?:p|tr|h[1-6]|div|li|table)>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakPattern();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"[ \t]*\n[ \t]*")]
    private static partial Regex LeadingSpace();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();
}
