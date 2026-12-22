using System.Diagnostics;
using BuildingBlocks.Contexts;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace BuildingBlocks.Middlewares;

public class TraceIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Trace-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        TraceContext.TraceId = traceId;
        context.Items[HeaderName] = traceId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = traceId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("TraceId", traceId))
        {
            await next(context);
        }
    }
}
