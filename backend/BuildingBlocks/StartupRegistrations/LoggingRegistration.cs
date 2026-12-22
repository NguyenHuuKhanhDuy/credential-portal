using BuildingBlocks.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Formatting.Compact;
using Serilog.Sinks.SystemConsole.Themes;

namespace BuildingBlocks.StartupRegistrations;

public static class LoggingRegistration
{
    /// <summary>One line per event: time, level, short source, trace id, message, then the exception (if any) on the lines below.</summary>
    private const string TextTemplate = "{Timestamp:HH:mm:ss.fff} {Level:u3} {Source,-28} {TraceId} {UserId}{NewLine}    {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Console output is readable text while developing and compact JSON everywhere else (log collectors parse it).
    /// Serilog:ConsoleFormat overrides this with "Text" or "Json"; the default "Auto" follows the environment.
    /// </summary>
    public static IHostBuilder UseLogging(this IHostBuilder host, string appName)
    {
        host.ConfigureServices(services => services.AddHttpContextAccessor());
        return host.UseSerilog((ctx, services, cfg) =>
        {
            cfg.ReadFrom.Configuration(ctx.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("App", appName)
                .Enrich.WithMachineName()
                .Enrich.With(new TraceIdEnricher())
                .Enrich.With(new ShortSourceEnricher())
                .Enrich.With(new UserIdEnricher(services.GetRequiredService<IHttpContextAccessor>()));

            var format = ctx.Configuration["Serilog:ConsoleFormat"] ?? "Auto";
            var text = format.Equals("Text", StringComparison.OrdinalIgnoreCase)
                || (format.Equals("Auto", StringComparison.OrdinalIgnoreCase) && ctx.HostingEnvironment.IsDevelopment());
            if (text)
            {
                cfg.WriteTo.Console(outputTemplate: TextTemplate, theme: AnsiConsoleTheme.Code);
            }
            else
            {
                cfg.WriteTo.Console(new RenderedCompactJsonFormatter());
            }
        });
    }
}
