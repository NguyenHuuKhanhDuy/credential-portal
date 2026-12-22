using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>https://developers.brevo.com/reference/sendtransacemail</summary>
public class BrevoEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<BrevoEmailSender> logger)
    : HttpEmailSender(http, renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", Options.Brevo.ApiKey);
        var payload = new Dictionary<string, object?>
        {
            ["sender"] = new { email = mail.FromAddress, name = mail.FromName },
            ["to"] = Map(mail.To),
            ["subject"] = mail.Subject,
            ["htmlContent"] = mail.HtmlBody,
            ["textContent"] = mail.TextBody
        };
        if (mail.Cc.Count > 0)
        {
            payload["cc"] = Map(mail.Cc);
        }

        if (mail.Bcc.Count > 0)
        {
            payload["bcc"] = Map(mail.Bcc);
        }

        if (mail.ReplyTo is not null)
        {
            payload["replyTo"] = new { email = mail.ReplyTo.Address, name = mail.ReplyTo.Name };
        }

        return await PostJsonAsync(request, payload, ct);
    }

    private static List<object> Map(IEnumerable<EmailAddress> addresses)
    {
        return addresses.Select(a => (object)new { email = a.Address, name = a.Name }).ToList();
    }
}
