using System.Net;
using BuildingBlocks.Extensions;
using BuildingBlocks.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Middlewares;

/// <summary>Last-resort safety net: only catches unexpected exceptions. Business errors must be returned by handlers via BaseResponse. Never leaks exception details to the client.</summary>
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public const string GenericCode = "EXH_ERR_001";

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499; // client closed the request
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            var message = LocalizationAccessor.Current?.Localize(GenericCode) ?? "Internal server error";
            await context.Response.WriteAsJsonAsync(BaseResponseExtension.ErrorEnvelope(message, GenericCode));
        }
    }
}
