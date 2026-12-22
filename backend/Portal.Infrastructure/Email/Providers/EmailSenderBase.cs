using BuildingBlocks.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>One mail ready to hand to a provider: already rendered, with both an HTML and a plain-text body. An address appears once, in the first of To, Cc, Bcc that lists it.</summary>
public record OutgoingEmail(
    string FromAddress,
    string? FromName,
    IReadOnlyList<EmailAddress> To,
    IReadOnlyList<EmailAddress> Cc,
    IReadOnlyList<EmailAddress> Bcc,
    EmailAddress? ReplyTo,
    string Subject,
    string HtmlBody,
    string TextBody)
{
    /// <summary>"Name &lt;address&gt;" (or just the address), quoted the way mail headers expect.</summary>
    public string FromHeader
    {
        get
        {
            return Header(new EmailAddress(FromAddress, FromName));
        }
    }

    public static string Header(EmailAddress address)
    {
        return new MailboxAddress(address.Name ?? string.Empty, address.Address).ToString();
    }

    public static List<string> Headers(IEnumerable<EmailAddress> addresses)
    {
        return addresses.Select(Header).ToList();
    }
}

/// <summary>Shared flow of every provider: render, hand over, turn any failure into a failed response so the job can retry.</summary>
public abstract class EmailSenderBase(IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger logger) : IEmailSender
{
    protected EmailOptions Options
    {
        get
        {
            return options.Value;
        }
    }

    public async Task<BaseResponse> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var response = new BaseResponse();
        var rendered = message.Prerendered ?? await renderer.RenderAsync(message.Kind, message.Language, message.Data, ct);
        var mail = Build(message, rendered);
        try
        {
            var error = await DeliverAsync(mail, ct);
            if (error is null)
            {
                response.Ok();
                return response;
            }

            logger.LogError("Email provider {Provider} rejected a {Kind} mail: {Error}", GetType().Name, message.Kind, error);
            response.ServiceUnavailable();
            return response;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Email provider {Provider} failed to send a {Kind} mail", GetType().Name, message.Kind);
            response.ServiceUnavailable();
            return response;
        }
    }

    private OutgoingEmail Build(EmailMessage message, RenderedEmail rendered)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var to = new List<EmailAddress>();
        Collect(to, seen, [new EmailAddress(message.To, message.ToName)]);
        Collect(to, seen, message.AlsoTo);
        var cc = new List<EmailAddress>();
        Collect(cc, seen, message.Cc);
        var bcc = new List<EmailAddress>();
        Collect(bcc, seen, message.Bcc);
        if (!message.SkipAutoBcc)
        {
            Collect(bcc, seen, options.Value.AlwaysBcc.Select(a => new EmailAddress(a)));
        }

        var replyTo = message.ReplyTo;
        if (replyTo is null && !string.IsNullOrWhiteSpace(options.Value.ReplyTo))
        {
            replyTo = new EmailAddress(options.Value.ReplyTo);
        }

        return new OutgoingEmail(options.Value.From, options.Value.FromName, to, cc, bcc, replyTo, rendered.Subject, rendered.HtmlBody, rendered.TextBody);
    }

    private static void Collect(List<EmailAddress> target, HashSet<string> seen, IEnumerable<EmailAddress>? source)
    {
        if (source is null)
        {
            return;
        }

        foreach (var address in source)
        {
            if (string.IsNullOrWhiteSpace(address.Address))
            {
                continue;
            }

            if (seen.Add(address.Address.Trim()))
            {
                target.Add(address with { Address = address.Address.Trim() });
            }
        }
    }

    /// <summary>Returns null when the provider accepted the mail, otherwise a short reason for the log (never a secret).</summary>
    protected abstract Task<string?> DeliverAsync(OutgoingEmail mail, CancellationToken ct);
}
