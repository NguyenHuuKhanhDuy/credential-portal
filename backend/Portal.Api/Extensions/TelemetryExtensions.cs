using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Portal.Api.Extensions;

public static class TelemetryExtensions
{
    public static IServiceCollection AddPortalTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        var endpoint = configuration["Otel:Endpoint"];
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(configuration["App:Name"] ?? "Portal.Api"))
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddEntityFrameworkCoreInstrumentation().AddSource("Npgsql");
                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    t.AddOtlpExporter(o => o.Endpoint = new Uri(endpoint));
                }
            });
        return services;
    }
}
