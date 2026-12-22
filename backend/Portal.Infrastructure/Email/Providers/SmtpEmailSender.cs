using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>Plain SMTP (any provider that offers it, including Gmail, Office 365, Amazon SES).</summary>
public class SmtpEmailSender(IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
    : EmailSenderBase(renderer, options, logger)
{
    protected override async Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct)
    {
        var smtp = Options.Smtp;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(mail.FromName ?? string.Empty, mail.FromAddress));
        message.To.AddRange(mail.To.Select(a => new MailboxAddress(a.Name ?? string.Empty, a.Address)));
        message.Cc.AddRange(mail.Cc.Select(a => new MailboxAddress(a.Name ?? string.Empty, a.Address)));
        message.Bcc.AddRange(mail.Bcc.Select(a => new MailboxAddress(a.Name ?? string.Empty, a.Address)));
        if (mail.ReplyTo is not null)
        {
            message.ReplyTo.Add(new MailboxAddress(mail.ReplyTo.Name ?? string.Empty, mail.ReplyTo.Address));
        }
        message.Subject = mail.Subject;
        var body = new BodyBuilder
        {
            HtmlBody = mail.HtmlBody,
            TextBody = mail.TextBody
        };
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient { Timeout = 15000 };
        var security = string.Equals(smtp.Encryption, "ssl", StringComparison.OrdinalIgnoreCase) ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(smtp.Host ?? string.Empty, smtp.Port, security, ct);
        if (!string.IsNullOrEmpty(smtp.Username))
        {
            await client.AuthenticateAsync(smtp.Username, smtp.Password ?? string.Empty, ct);
        }

        await client.SendAsync(new SendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
        return null;
    }
}
