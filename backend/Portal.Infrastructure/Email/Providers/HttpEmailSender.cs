using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

/// <summary>Base for providers that take a mail over HTTPS.</summary>
public abstract class HttpEmailSender(HttpClient http, IEmailTemplateRenderer renderer, IOptions<EmailOptions> options, ILogger logger)
    : EmailSenderBase(renderer, options, logger)
{
    protected HttpClient Http
    {
        get
        {
            return http;
        }
    }

    protected static async Task<string?> ToResultAsync(HttpResponseMessage reply, CancellationToken ct)
    {
        if (reply.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await reply.Content.ReadAsStringAsync(ct);
        if (body.Length > 500)
        {
            body = body[..500];
        }

        return $"HTTP {(int)reply.StatusCode}: {body}";
    }

    protected async Task<string?> PostJsonAsync(HttpRequestMessage request, object payload, CancellationToken ct)
    {
        request.Content = JsonContent.Create(payload);
        using var reply = await http.SendAsync(request, ct);
        return await ToResultAsync(reply, ct);
    }
}
