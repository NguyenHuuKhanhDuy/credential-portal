using System.Text.Json;
using System.Text.Json.Nodes;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Portal.Application.Common.Behaviors;

/// <summary>Logs every request at Debug level with secrets masked, so passwords, tokens and codes never reach the logs.</summary>
public class LoggingMaskBehavior<TRequest, TResponse>(ILogger<LoggingMaskBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly string[] SensitiveKeys = ["password", "passphrase", "token", "code", "secret", "challenge", "recovery"];
    // Exact names that carry what a partner or a sender typed into a credential link.
    private static readonly string[] SensitiveNames = ["text", "fileBase64"];
    private const string Mask = "***";

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Handling {Request} {Payload}", typeof(TRequest).Name, MaskPayload(request));
        }
        return await next();
    }

    public static string MaskPayload(object request)
    {
        try
        {
            var node = JsonSerializer.SerializeToNode(request, request.GetType());
            MaskNode(node);
            return node?.ToJsonString() ?? string.Empty;
        }
        catch (Exception)
        {
            return "<unserializable>";
        }
    }

    private static void MaskNode(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in obj.Select(p => p.Key).ToList())
            {
                if ((SensitiveKeys.Any(s => key.Contains(s, StringComparison.OrdinalIgnoreCase)) || SensitiveNames.Contains(key, StringComparer.OrdinalIgnoreCase)) && obj[key] is not null)
                {
                    obj[key] = Mask;
                }
                else
                {
                    MaskNode(obj[key]);
                }
            }
        }
        else if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                MaskNode(item);
            }
        }
    }
}
