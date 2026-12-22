using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>https://documentation.mailgun.com/docs/mailgun/api-reference/send/mailgun/messages</summary>
public class MailgunEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<MailgunEmailSender> logger)
    : HttpEmailSender(http, renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        var mailgun = Options.Mailgun;
        var url = $"{mailgun.BaseUrl.TrimEnd('/')}/v3/{mailgun.Domain}/messages";
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"api:{mailgun.ApiKey}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        // Mailgun takes a repeated field for each extra recipient.
        var fields = new List<KeyValuePair<string, string>>
        {
            new("from", mail.FromHeader),
            new("subject", mail.Subject),
            new("text", mail.TextBody),
            new("html", mail.HtmlBody)
        };
        foreach (var header in OutgoingEmail.Headers(mail.To))
        {
            fields.Add(new("to", header));
        }

        foreach (var header in OutgoingEmail.Headers(mail.Cc))
        {
            fields.Add(new("cc", header));
        }

        foreach (var header in OutgoingEmail.Headers(mail.Bcc))
        {
            fields.Add(new("bcc", header));
        }

        if (mail.ReplyTo is not null)
        {
            fields.Add(new("h:Reply-To", OutgoingEmail.Header(mail.ReplyTo)));
        }

        request.Content = new FormUrlEncodedContent(fields);
        using var reply = await Http.SendAsync(request, ct);
        return await ToResultAsync(reply, ct);
    }
}
