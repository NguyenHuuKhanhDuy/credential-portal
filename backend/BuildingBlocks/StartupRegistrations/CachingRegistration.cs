using BuildingBlocks.Caching;
using BuildingBlocks.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.StartupRegistrations;

public static class CachingRegistration
{
    public static IServiceCollection AddRedisCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetOptions<RedisOptions>(RedisOptions.OptionName);
        services.AddStackExchangeRedisCache(o =>
        {
            o.Configuration = options.ConnectionString + ",abortConnect=false,connectTimeout=2000,syncTimeout=2000";
            o.InstanceName = options.InstanceName;
        });
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddHealthChecks().AddCheck<BuildingBlocks.Health.RedisHealthCheck>("redis");
        return services;
    }
}
