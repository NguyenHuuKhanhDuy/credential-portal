using Portal.Application.Localization;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Portal.Application.Common.Behaviors;
using Portal.Application.Permissions;

namespace Portal.Application.ServiceRegistration;

public static class ApplicationRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationRegistration).Assembly;
        services.AddMediatR(c => c.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingMaskBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped<Portal.Application.Common.Services.SessionIssuer>();
        services.AddScoped<Portal.Application.Common.Services.UserScope>();
        services.AddScoped<Portal.Application.Common.Services.ExportService>();
        services.AddScoped<Portal.Application.Common.Services.AdminGuard>();
        services.AddScoped<Portal.Application.Common.Services.GrantGuard>();
        services.AddScoped<Portal.Application.Features.Credentials.Services.CredentialAccess>();
        services.AddScoped<Portal.Application.Features.Credentials.Services.CredentialContent>();
        services.AddScoped<Portal.Application.Features.Credentials.Services.CredentialActivity>();
        services.AddScoped<Portal.Application.Features.Credentials.Services.LinkAddress>();
        services.AddScoped<Portal.Application.Features.Credentials.Links.LinkGate>();
        services.AddScoped<Portal.Application.Features.Credentials.Public.PublicLinkService>();

        services.AddSingleton<PermissionCatalog>();
        services.AddSingleton<LabelCatalog>();
        return services;
    }
}
