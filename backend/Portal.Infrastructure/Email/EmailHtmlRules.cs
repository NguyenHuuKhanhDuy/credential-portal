using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Portal.Application.Features.EmailTemplates;

namespace Portal.Infrastructure.Email;

/// <summary>
/// The rules the HTML of a template must follow. They run while the admin types (the screen mirrors them) and again
/// when the template is saved or a test is sent. The sanitiser still filters whatever is finally sent.
/// </summary>
public static partial class EmailHtmlRules
{
    private static readonly string[] ForbiddenTags =
    [
        "script", "iframe", "frame", "frameset", "form", "object", "embed", "applet", "base", "link", "meta", "style",
        "input", "button", "textarea", "select", "option", "svg", "math", "video", "audio", "canvas",
    ];

    private static readonly string[] UrlAttributes = ["href", "src", "action", "formaction", "xlink:href", "background", "poster", "srcset"];

    public static List<EmailTemplateIssue> Check(EmailTemplateDefinition definition, string html)
    {
        var issues = new List<EmailTemplateIssue>();
        var field = EmailFields.Html;
        if (string.IsNullOrWhiteSpace(html))
        {
            issues.Add(new EmailTemplateIssue(field, "required", null, null));
            return issues;
        }

        if (Encoding.UTF8.GetByteCount(html) > EmailHtmlLimits.MaxBytes)
        {
            issues.Add(new EmailTemplateIssue(field, "too_large", null, null));
        }

        var lines = LineStarts(html);
        var masked = CommentPattern().Replace(html, m => Blank(m.Value));
        var used = new HashSet<string>();
        CheckVariables(definition, masked, lines, used, issues);
        CheckMarkup(definition, masked, lines, issues);

        foreach (var name in definition.Required)
        {
            if (!used.Contains(name))
            {
                issues.Add(new EmailTemplateIssue(field, "missing_variable", name, null));
            }
        }

        return issues
            .GroupBy(i => (i.Code, i.Variable, i.Line))
            .Select(g => g.First())
            .OrderBy(i => i.Line ?? int.MaxValue)
            .ToList();
    }

    public static string? Closest(string name, IReadOnlyList<string> candidates)
    {
        string? best = null;
        var bestDistance = int.MaxValue;
        foreach (var candidate in candidates)
        {
            var distance = Distance(name, candidate);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        if (bestDistance <= 3)
        {
            return best;
        }

        return null;
    }

    private static void CheckVariables(EmailTemplateDefinition definition, string html, List<int> lines, HashSet<string> used, List<EmailTemplateIssue> issues)
    {
        var field = EmailFields.Html;
        var rest = new StringBuilder(html);
        foreach (Match match in VariablePattern().Matches(html))
        {
            var line = LineOf(lines, match.Index);
            var inner = match.Groups[1].Value.Trim();
            if (!PlainName().IsMatch(inner))
            {
                issues.Add(new EmailTemplateIssue(field, "syntax", inner, null, line));
            }
            else if (!definition.Variables.Contains(inner))
            {
                issues.Add(new EmailTemplateIssue(field, "unknown_variable", inner, Closest(inner, definition.Variables), line));
            }
            else
            {
                used.Add(inner);
            }

            for (var i = match.Index; i < match.Index + match.Length; i++)
            {
                rest[i] = ' ';
            }
        }

        var open = rest.ToString().IndexOf("{{", StringComparison.Ordinal);
        if (open >= 0)
        {
            issues.Add(new EmailTemplateIssue(field, "syntax", "{{", null, LineOf(lines, open)));
        }
    }

    private static void CheckMarkup(EmailTemplateDefinition definition, string masked, List<int> lines, List<EmailTemplateIssue> issues)
    {
        var field = EmailFields.Html;
        foreach (Match tag in TagPattern().Matches(masked))
        {
            if (tag.Groups[1].Value == "/")
            {
                continue;
            }

            var line = LineOf(lines, tag.Index);
            var name = tag.Groups[2].Value.ToLowerInvariant();
            if (name == "img")
            {
                issues.Add(new EmailTemplateIssue(field, "forbidden_image", name, null, line));
            }
            else if (ForbiddenTags.Contains(name))
            {
                issues.Add(new EmailTemplateIssue(field, "forbidden_tag", name, null, line));
            }

            foreach (Match attribute in AttributePattern().Matches(tag.Groups[3].Value))
            {
                CheckAttribute(definition, name, attribute, line, issues);
            }
        }
    }

    private static void CheckAttribute(EmailTemplateDefinition definition, string tag, Match attribute, int line, List<EmailTemplateIssue> issues)
    {
        var field = EmailFields.Html;
        var name = attribute.Groups[1].Value.ToLowerInvariant();
        var value = attribute.Groups[2].Success ? attribute.Groups[2].Value : attribute.Groups[3].Success ? attribute.Groups[3].Value : attribute.Groups[4].Value;
        if (name.StartsWith("on", StringComparison.Ordinal))
        {
            issues.Add(new EmailTemplateIssue(field, "forbidden_attribute", name, null, line));
            return;
        }

        var normalized = Normalize(value);
        if (normalized.Contains("javascript:") || normalized.Contains("vbscript:") || normalized.Contains("expression(") || normalized.Contains("url("))
        {
            issues.Add(new EmailTemplateIssue(field, "forbidden_url", name, null, line));
            return;
        }

        if (UrlAttributes.Contains(name) && normalized.StartsWith("data:", StringComparison.Ordinal))
        {
            issues.Add(new EmailTemplateIssue(field, "forbidden_url", name, null, line));
            return;
        }

        if (tag == "a" && name == "href")
        {
            var variable = WholeVariable().Match(value.Trim());
            if (!variable.Success || !definition.Links.Contains(variable.Groups[1].Value))
            {
                issues.Add(new EmailTemplateIssue(field, "link_must_be_variable", null, definition.LinkVariable, line));
            }
        }
    }

    // Browsers ignore whitespace, control characters and entities inside a scheme, so "java&#x09;script:" must not slip through.
    private static string Normalize(string value)
    {
        var decoded = WebUtility.HtmlDecode(value);
        var builder = new StringBuilder();
        foreach (var c in decoded)
        {
            if (!char.IsWhiteSpace(c) && !char.IsControl(c))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }

    private static string Blank(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (c == '\n')
            {
                builder.Append('\n');
            }
            else
            {
                builder.Append(' ');
            }
        }

        return builder.ToString();
    }

    private static List<int> LineStarts(string html)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < html.Length; i++)
        {
            if (html[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }

        return starts;
    }

    private static int LineOf(List<int> starts, int index)
    {
        var position = starts.BinarySearch(index);
        if (position >= 0)
        {
            return position + 1;
        }

        return ~position;
    }

    private static int Distance(string a, string b)
    {
        var row = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            row[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            var previous = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var current = row[j];
                var cost = 0;
                if (a[i - 1] != b[j - 1])
                {
                    cost = 1;
                }

                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), previous + cost);
                previous = current;
            }
        }

        return row[b.Length];
    }

    [GeneratedRegex(@"\{\{(.*?)\}\}", RegexOptions.Singleline)]
    private static partial Regex VariablePattern();

    [GeneratedRegex(@"^[a-z][a-z0-9_]*$")]
    private static partial Regex PlainName();

    [GeneratedRegex(@"^\{\{\s*([a-z][a-z0-9_]*)\s*\}\}$")]
    private static partial Regex WholeVariable();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"<(/?)([A-Za-z][A-Za-z0-9:-]*)((?:""[^""]*""|'[^']*'|[^'"">])*)>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"([^\s""'<>/=]+)(?:\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'=<>`]+)))?")]
    private static partial Regex AttributePattern();
}
