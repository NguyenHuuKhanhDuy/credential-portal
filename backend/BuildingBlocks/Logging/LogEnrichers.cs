using BuildingBlocks.Contexts;
using Microsoft.AspNetCore.Http;
using Serilog.Core;
using Serilog.Events;

namespace BuildingBlocks.Logging;

/// <summary>Adds the request trace id to every log event so logs can be matched with the traceId returned to clients.</summary>
public class TraceIdEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var traceId = TraceContext.TraceId;
        if (traceId is not null)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("TraceId", traceId));
        }
    }
}

/// <summary>Adds the authenticated user id ("sub" claim) when the event is written inside a request.</summary>
public class UserIdEnricher(IHttpContextAccessor accessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var userId = accessor.HttpContext?.User.FindFirst("sub")?.Value;
        if (userId is not null)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("UserId", userId));
        }
    }
}

/// <summary>Adds Source: the last part of the logger name ("Portal.Application.Features.Users.CreateUserHandler" becomes "CreateUserHandler").</summary>
public class ShortSourceEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        if (!logEvent.Properties.TryGetValue("SourceContext", out var value) || value is not ScalarValue { Value: string full })
        {
            return;
        }

        var lastDot = full.LastIndexOf('.');
        var shortName = lastDot >= 0 ? full[(lastDot + 1)..] : full;
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("Source", shortName));
    }
}
