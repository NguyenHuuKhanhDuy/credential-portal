using Microsoft.OpenApi;
using Portal.Application.Options;
using Scalar.AspNetCore;

namespace Portal.Api.Extensions;

public static class SwaggerExtensions
{
    public const string DocName = "v1";

    public static IServiceCollection AddPortalSwagger(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetSection(SwaggerOptions.OptionName).Get<SwaggerOptions>()?.Enabled ?? false)
        {
            return services;
        }
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc(DocName, new OpenApiInfo { Title = "Portal API", Version = "v1" });
            o.CustomSchemaIds(SchemaId);
            o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", Description = "Access token (15 phút)" });
            o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
            o.SupportNonNullableReferenceTypes();
        });
        return services;
    }

    private static string SchemaId(Type t)
    {
        if (!t.IsGenericType)
        {
            return t.Name;
        }
        var name = t.Name[..t.Name.IndexOf('`')];
        return name + "Of" + string.Join("And", t.GetGenericArguments().Select(SchemaId));
    }

    public static WebApplication UsePortalSwagger(this WebApplication app)
    {
        if (!(app.Configuration.GetSection(SwaggerOptions.OptionName).Get<SwaggerOptions>()?.Enabled ?? false))
        {
            return app;
        }
        app.UseSwagger(o => o.RouteTemplate = "openapi/{documentName}.json");
        app.UseSwaggerUI(o => { o.SwaggerEndpoint($"/openapi/{DocName}.json", "Portal API v1"); o.RoutePrefix = "swagger"; });
        app.MapScalarApiReference("/docs", o => o.WithOpenApiRoutePattern("/openapi/{documentName}.json").WithTitle("Portal API"));
        return app;
    }
}
