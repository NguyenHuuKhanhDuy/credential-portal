using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>https://www.twilio.com/docs/sendgrid/api-reference/mail-send/mail-send</summary>
public class SendGridEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<SendGridEmailSender> logger)
    : HttpEmailSender(http, renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.SendGrid.ApiKey);
        var personalization = new Dictionary<string, object?> { ["to"] = Map(mail.To) };
        if (mail.Cc.Count > 0)
        {
            personalization["cc"] = Map(mail.Cc);
        }

        if (mail.Bcc.Count > 0)
        {
            personalization["bcc"] = Map(mail.Bcc);
        }

        var payload = new Dictionary<string, object?>
        {
            ["personalizations"] = new[] { personalization },
            ["from"] = new { email = mail.FromAddress, name = mail.FromName },
            ["subject"] = mail.Subject,
            // SendGrid requires text/plain before text/html.
            ["content"] = new[]
            {
                new { type = "text/plain", value = mail.TextBody },
                new { type = "text/html", value = mail.HtmlBody }
            }
        };
        if (mail.ReplyTo is not null)
        {
            payload["reply_to"] = new { email = mail.ReplyTo.Address, name = mail.ReplyTo.Name };
        }

        return await PostJsonAsync(request, payload, ct);
    }

    private static List<object> Map(IEnumerable<EmailAddress> addresses)
    {
        return addresses.Select(a => (object)new { email = a.Address, name = a.Name }).ToList();
    }
}
