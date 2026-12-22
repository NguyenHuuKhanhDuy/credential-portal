using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>https://postmarkapp.com/developer/api/email-api</summary>
public class PostmarkEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<PostmarkEmailSender> logger)
    : HttpEmailSender(http, renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.postmarkapp.com/email");
        request.Headers.Add("X-Postmark-Server-Token", Options.Postmark.ApiKey);
        request.Headers.Add("Accept", "application/json");
        var payload = new Dictionary<string, object?>
        {
            ["From"] = mail.FromHeader,
            ["To"] = string.Join(",", OutgoingEmail.Headers(mail.To)),
            ["Subject"] = mail.Subject,
            ["HtmlBody"] = mail.HtmlBody,
            ["TextBody"] = mail.TextBody,
            ["MessageStream"] = "outbound"
        };
        if (mail.Cc.Count > 0)
        {
            payload["Cc"] = string.Join(",", OutgoingEmail.Headers(mail.Cc));
        }

        if (mail.Bcc.Count > 0)
        {
            payload["Bcc"] = string.Join(",", OutgoingEmail.Headers(mail.Bcc));
        }

        if (mail.ReplyTo is not null)
        {
            payload["ReplyTo"] = OutgoingEmail.Header(mail.ReplyTo);
        }

        return await PostJsonAsync(request, payload, ct);
    }
}
