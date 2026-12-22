using BuildingBlocks.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email;

/// <summary>Default sender while no email provider is chosen: only logs, nothing is sent. Links (which contain tokens) are logged only when Email:LogLinks = true.</summary>
public class LoggingEmailSender(IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public async Task<BaseResponse> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var rendered = message.Prerendered ?? await renderer.RenderAsync(message.Kind, message.Language, message.Data, ct);
        if (options.Value.LogLinks)
        {
            logger.LogWarning("[EMAIL-STUB] To={To} Kind={Kind} Subject={Subject}\n{Body}", message.To, message.Kind, rendered.Subject, rendered.TextBody);
        }
        else
        {
            logger.LogInformation("[EMAIL-STUB] To={To} Kind={Kind} Subject={Subject} (no provider configured; body not logged)", message.To, message.Kind, rendered.Subject);
        }

        return new BaseResponse().Ok();
    }
}
