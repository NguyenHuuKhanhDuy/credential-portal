using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.StartupRegistrations;

public static class CorsRegistration
{
    public const string PolicyName = "_allowSpecificOrigins";

    public static IServiceCollection AddCorsLayer(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddPolicy(PolicyName, p =>
        {
            if (origins.Length > 0)
            {
                p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithExposedHeaders("X-Trace-Id", "Retry-After", "Content-Disposition");
            }
        }));
        return services;
    }

    public static WebApplication UseCorsLayer(this WebApplication app)
    {
        app.UseCors(PolicyName);
        return app;
    }
}
