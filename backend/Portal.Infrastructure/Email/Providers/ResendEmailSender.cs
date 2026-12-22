using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>https://resend.com/docs/api-reference/emails/send-email</summary>
public class ResendEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<ResendEmailSender> logger)
    : HttpEmailSender(http, renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.Resend.ApiKey);
        var payload = new Dictionary<string, object?>
        {
            ["from"] = mail.FromHeader,
            ["to"] = OutgoingEmail.Headers(mail.To),
            ["subject"] = mail.Subject,
            ["html"] = mail.HtmlBody,
            ["text"] = mail.TextBody
        };
        if (mail.Cc.Count > 0)
        {
            payload["cc"] = OutgoingEmail.Headers(mail.Cc);
        }

        if (mail.Bcc.Count > 0)
        {
            payload["bcc"] = OutgoingEmail.Headers(mail.Bcc);
        }

        if (mail.ReplyTo is not null)
        {
            payload["reply_to"] = OutgoingEmail.Header(mail.ReplyTo);
        }

        return await PostJsonAsync(request, payload, ct);
    }
}
