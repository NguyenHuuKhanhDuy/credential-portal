using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Portal.Application.Features.EmailTemplates;

namespace Portal.Infrastructure.Email;

/// <summary>The fixed layout of every system email: tables with inline styles, 600px wide, system fonts, no images.</summary>
public static partial class EmailLayout
{
    private const string Font = "font-family:-apple-system,Segoe UI,Roboto,Helvetica,Arial,sans-serif;";

    /// <summary>Text to HTML: encode everything, then **bold**, blank line = new paragraph, single newline = line break.</summary>
    public static string Paragraphs(string text, string style)
    {
        var builder = new StringBuilder();
        foreach (var block in Regex.Split(text.Replace("\r\n", "\n").Trim(), "\n\\s*\n"))
        {
            if (string.IsNullOrWhiteSpace(block))
            {
                continue;
            }

            var encoded = WebUtility.HtmlEncode(block.Trim()).Replace("\n", "<br>");
            encoded = BoldPattern().Replace(encoded, "<strong>$1</strong>");
            builder.Append("<p style=\"").Append(style).Append("\">").Append(encoded).Append("</p>");
        }

        return builder.ToString();
    }

    public static string Html(string company, string preheader, string heading, string body, string? button, string? link, EmailSystemParts parts)
    {
        string enc(string? value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        var paragraph = "margin:0 0 14px;font-size:15px;line-height:1.6;color:#0f1115;" + Font;
        var small = "margin:0 0 10px;font-size:13px;line-height:1.5;color:#5b6070;" + Font;
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><body style=\"margin:0;padding:0;background:#f5f6f8;\">");
        html.Append("<div style=\"display:none;max-height:0;overflow:hidden;opacity:0;\">").Append(enc(preheader)).Append("</div>");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#f5f6f8;\"><tr><td align=\"center\" style=\"padding:24px 12px;\">");
        html.Append("<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:600px;width:100%;background:#ffffff;border:1px solid #e8e9ed;border-radius:12px;\">");
        html.Append("<tr><td style=\"padding:20px 28px;border-bottom:1px solid #e8e9ed;").Append(Font).Append("font-size:15px;font-weight:700;color:#0f1115;\">").Append(enc(company)).Append("</td></tr>");
        html.Append("<tr><td style=\"padding:28px;\">");
        html.Append("<h1 style=\"margin:0 0 16px;font-size:22px;line-height:1.3;color:#0f1115;").Append(Font).Append("\">").Append(enc(heading)).Append("</h1>");
        html.Append(Paragraphs(body, paragraph));
        if (parts.Facts.Count > 0)
        {
            html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:4px 0 18px;background:#f5f6f8;border-radius:8px;\">");
            foreach (var fact in parts.Facts)
            {
                html.Append("<tr><td style=\"padding:8px 14px;width:40%;font-size:13px;color:#5b6070;").Append(Font).Append("\">").Append(enc(fact.Label)).Append("</td>");
                html.Append("<td style=\"padding:8px 14px;font-size:14px;color:#0f1115;").Append(Font).Append("\">").Append(enc(fact.Value)).Append("</td></tr>");
            }

            html.Append("</table>");
        }

        if (!string.IsNullOrWhiteSpace(button) && !string.IsNullOrWhiteSpace(link))
        {
            html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:8px 0 18px;\"><tr><td style=\"background:#2f5bea;border-radius:8px;\">");
            html.Append("<a href=\"").Append(enc(link)).Append("\" style=\"display:inline-block;min-height:44px;line-height:44px;padding:0 24px;color:#ffffff;font-size:15px;font-weight:600;text-decoration:none;").Append(Font).Append("\">").Append(enc(button)).Append("</a>");
            html.Append("</td></tr></table>");
            if (!string.IsNullOrWhiteSpace(parts.FallbackLine))
            {
                html.Append(Paragraphs(parts.FallbackLine, small));
            }
        }

        if (!string.IsNullOrWhiteSpace(parts.Note))
        {
            html.Append(Paragraphs(parts.Note, small));
        }

        html.Append("</td></tr>");
        html.Append("<tr><td style=\"padding:16px 28px;border-top:1px solid #e8e9ed;font-size:12px;line-height:1.5;color:#8a8fa0;").Append(Font).Append("\">").Append(enc(parts.Footer)).Append("</td></tr>");
        html.Append("</table></td></tr></table></body></html>");
        return html.ToString();
    }

    public static string Text(string heading, string body, string? button, string? link, EmailSystemParts parts)
    {
        var text = new StringBuilder();
        text.AppendLine(heading).AppendLine();
        text.AppendLine(body.Replace("**", string.Empty)).AppendLine();
        foreach (var fact in parts.Facts)
        {
            text.Append(fact.Label).Append(": ").AppendLine(fact.Value);
        }

        if (!string.IsNullOrWhiteSpace(button) && !string.IsNullOrWhiteSpace(link))
        {
            text.AppendLine().Append(button).Append(": ").AppendLine(link);
        }

        if (!string.IsNullOrWhiteSpace(parts.Note))
        {
            text.AppendLine().AppendLine(parts.Note);
        }

        text.AppendLine().AppendLine(parts.Footer);
        return text.ToString();
    }

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex BoldPattern();
}
