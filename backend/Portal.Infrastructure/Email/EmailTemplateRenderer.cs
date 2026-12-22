using System.Net;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.EmailTemplates;
using Portal.Application.Features.Settings;
using Portal.Application.Localization;
using Portal.Domain.Localization;
using Scriban;
using Scriban.Runtime;
using Scriban.Syntax;

namespace Portal.Infrastructure.Email;

/// <summary>
/// Builds a system email: the subject, preheader and HTML come from the template row in the database and are filled
/// with Scriban; the filled HTML is then sanitised against an allowlist before it is sent.
/// </summary>
public class EmailTemplateRenderer(IUnitOfWork uow, LabelCatalog labels, ISettingsService settings) : IEmailTemplateRenderer
{
    public const string SystemGroup = "email.system";
    public const string SampleGroup = "email.sample";

    public async Task<RenderedEmail> RenderAsync(EmailKind kind, string language, IReadOnlyDictionary<string, string> data, CancellationToken ct = default)
    {
        var values = new Dictionary<string, string>(data);
        if (!values.ContainsKey("ten_cong_ty"))
        {
            values["ten_cong_ty"] = await CompanyNameAsync(ct);
        }

        if (kind == EmailKind.Notification)
        {
            return RenderNotification(language, values);
        }

        var definition = EmailTemplateCatalog.Find(kind);
        if (definition is null)
        {
            throw new InvalidOperationException($"No email template is defined for '{kind}'.");
        }

        var row = await uow.EmailTemplate.GetAll().AsNoTracking().FirstOrDefaultAsync(t => t.Key == definition.Key, ct);
        if (row is null)
        {
            throw new InvalidOperationException($"Email template '{definition.Key}' is missing from the database.");
        }

        var text = new EmailTemplateText();
        foreach (var field in row.Fields)
        {
            text.Fields[field.Key] = field.Value.Localize(language);
        }

        if (definition.LinkVariable is { } linkVariable && values.TryGetValue("link", out var link))
        {
            values[linkVariable] = link;
        }

        values[EmailTemplateCatalog.LogoVariable] = LogoMarkup(values["ten_cong_ty"]);
        return Compose(text, values, string.Empty, definition.BodyOnly);
    }

    public async Task<RenderedEmail> RenderDraftAsync(string key, string language, EmailTemplateText draft, CancellationToken ct = default)
    {
        var definition = EmailTemplateCatalog.Find(key);
        if (definition is null)
        {
            throw new InvalidOperationException($"Unknown email template '{key}'.");
        }

        var values = await SampleValuesAsync(definition, language, ct);
        var prefix = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? "[Test] " : "[Thử] ";
        return Compose(draft, values, prefix, definition.BodyOnly);
    }

    public async Task<EmailPreviewData> GetPreviewDataAsync(string key, string language, CancellationToken ct = default)
    {
        var definition = EmailTemplateCatalog.Find(key);
        if (definition is null)
        {
            throw new InvalidOperationException($"Unknown email template '{key}'.");
        }

        var values = await SampleValuesAsync(definition, language, ct);
        return new EmailPreviewData(values);
    }

    public IReadOnlyList<EmailTemplateIssue> Validate(string key, EmailTemplateText text)
    {
        var definition = EmailTemplateCatalog.Find(key);
        var issues = new List<EmailTemplateIssue>();
        if (definition is null)
        {
            return issues;
        }

        foreach (var field in definition.Fields)
        {
            if (field.Name == EmailFields.Html)
            {
                issues.AddRange(EmailHtmlRules.Check(definition, text.Get(field.Name)));
            }
            else
            {
                CheckField(definition, field, text.Get(field.Name), issues);
            }
        }

        return issues;
    }

    private static void CheckField(EmailTemplateDefinition definition, EmailFieldDefinition definitionOfField, string value, List<EmailTemplateIssue> issues)
    {
        var field = definitionOfField.Name;
        if (definitionOfField.Required && string.IsNullOrWhiteSpace(value))
        {
            issues.Add(new EmailTemplateIssue(field, "required", null, null));
            return;
        }

        if (definitionOfField.Limit is { } limit && value.Length > limit)
        {
            issues.Add(new EmailTemplateIssue(field, "too_long", null, null));
        }

        var template = Template.Parse(value);
        if (template.HasErrors)
        {
            issues.Add(new EmailTemplateIssue(field, "syntax", null, null));
            return;
        }

        var statements = template.Page?.Body?.Statements;
        if (statements is null)
        {
            return;
        }

        foreach (var statement in statements)
        {
            if (statement is ScriptRawStatement || statement is ScriptNopStatement || IsCodeBoundary(statement))
            {
                continue;
            }

            if (statement is ScriptExpressionStatement { Expression: ScriptVariableGlobal variable })
            {
                if (definition.BodyOnly.Contains(variable.Name))
                {
                    issues.Add(new EmailTemplateIssue(field, "unknown_variable", variable.Name, null));
                }
                else if (!definition.Variables.Contains(variable.Name))
                {
                    issues.Add(new EmailTemplateIssue(field, "unknown_variable", variable.Name, EmailHtmlRules.Closest(variable.Name, definition.Variables)));
                }

                continue;
            }

            issues.Add(new EmailTemplateIssue(field, "syntax", statement.ToString()?.Trim(), null));
        }
    }

    // The parser reports the opening and closing braces of a code block as statements of their own.
    private static bool IsCodeBoundary(ScriptStatement statement)
    {
        var text = statement.ToString()?.Trim();
        return text == "{{" || text == "}}";
    }

    private async Task<string> CompanyNameAsync(CancellationToken ct)
    {
        var company = await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct);
        return company.Name;
    }

    private async Task<Dictionary<string, string>> SampleValuesAsync(EmailTemplateDefinition definition, string language, CancellationToken ct)
    {
        var values = new Dictionary<string, string>();
        foreach (var name in definition.Variables)
        {
            var label = labels.Find(SampleGroup, name);
            if (label is null && definition.Links.Contains(name))
            {
                label = labels.Find(SampleGroup, "link");
            }

            values[name] = label?.Localize(language) ?? name;
        }

        var company = await CompanyNameAsync(ct);
        if (!string.IsNullOrWhiteSpace(company))
        {
            values["ten_cong_ty"] = company;
        }

        values[EmailTemplateCatalog.LogoVariable] = LogoMarkup(values.GetValueOrDefault("ten_cong_ty") ?? string.Empty);
        return values;
    }

    /// <summary>The logo as email-safe HTML: a rounded square with the first letter of the company name (data-URL logos are blocked by mail clients).</summary>
    public static string LogoMarkup(string company)
    {
        var letter = "N";
        foreach (var c in company)
        {
            if (char.IsLetterOrDigit(c))
            {
                letter = char.ToUpperInvariant(c).ToString();
                break;
            }
        }

        return "<span style=\"display:inline-block;width:28px;height:28px;line-height:28px;border-radius:8px;background:#2f5bea;color:#ffffff;text-align:center;font-size:14px;font-weight:700;vertical-align:middle\">"
            + WebUtility.HtmlEncode(letter) + "</span>";
    }

    private static RenderedEmail Compose(EmailTemplateText text, IReadOnlyDictionary<string, string> values, string subjectPrefix, IReadOnlyList<string> bodyOnly)
    {
        var outside = values.Where(v => !bodyOnly.Contains(v.Key)).ToDictionary(v => v.Key, v => v.Value);
        var subject = subjectPrefix + Fill(text.Get(EmailFields.Subject), outside);
        var preheader = Fill(text.Get(EmailFields.Preheader), outside);
        var filled = FillHtml(text.Get(EmailFields.Html), values);
        var body = EmailHtmlSanitizer.Sanitize(filled);
        return new RenderedEmail(subject, EmailHtmlSanitizer.Document(preheader, body), EmailHtmlSanitizer.ToText(body));
    }

    private RenderedEmail RenderNotification(string language, IReadOnlyDictionary<string, string> values)
    {
        values.TryGetValue("subject", out var subject);
        values.TryGetValue("text", out var text);
        values.TryGetValue("name", out var name);
        var hello = labels.Find(SystemGroup, "hello")?.Localize(language) ?? string.Empty;
        var body = Fill(hello, new Dictionary<string, string> { ["ten_nguoi_nhan"] = name ?? string.Empty }) + "\n" + (text ?? string.Empty);
        var footer = labels.Find(SystemGroup, "footer")?.Localize(language) ?? string.Empty;
        var parts = new EmailSystemParts(values.GetValueOrDefault("ten_cong_ty") ?? string.Empty, string.Empty, string.Empty, Fill(footer, values), []);
        var html = EmailLayout.Html(parts.CompanyName, string.Empty, subject ?? string.Empty, body, null, null, parts);
        return new RenderedEmail(subject ?? string.Empty, html, EmailLayout.Text(subject ?? string.Empty, body, null, null, parts));
    }

    /// <summary>Fills {{ variable }} placeholders. Values are plain text; escaping happens when the text goes into HTML.</summary>
    public static string Fill(string source, IReadOnlyDictionary<string, string> values)
    {
        return Render(source, values);
    }

    /// <summary>Fills the HTML of a template: every value is HTML-encoded except the ones that are ready-made markup.</summary>
    public static string FillHtml(string source, IReadOnlyDictionary<string, string> values)
    {
        var safe = new Dictionary<string, string>();
        foreach (var pair in values)
        {
            if (EmailTemplateCatalog.RawVariables.Contains(pair.Key))
            {
                safe[pair.Key] = pair.Value;
            }
            else
            {
                safe[pair.Key] = WebUtility.HtmlEncode(pair.Value);
            }
        }

        return Render(source, safe);
    }

    private static string Render(string source, IReadOnlyDictionary<string, string> values)
    {
        var template = Template.Parse(source);
        if (template.HasErrors)
        {
            return source;
        }

        var model = new ScriptObject();
        foreach (var pair in values)
        {
            model[pair.Key] = pair.Value;
        }

        var context = new TemplateContext { StrictVariables = false };
        context.PushGlobal(model);
        return template.Render(context);
    }
}
