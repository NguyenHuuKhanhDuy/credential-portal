using BuildingBlocks.Caching;
using Portal.Api.Realtime;
using Portal.Application.Common.Interfaces;
using StackExchange.Redis;

namespace Portal.Api.Extensions;

public static class RealtimeExtensions
{
    /// <summary>SignalR, with Redis as the backplane so that several API instances reach each other's connections.</summary>
    public static IServiceCollection AddPortalRealtime(this IServiceCollection services, IConfiguration configuration)
    {
        var signalR = services.AddSignalR();
        var redis = configuration.GetSection("Redis").Get<RedisOptions>()?.ConnectionString;
        if (!string.IsNullOrWhiteSpace(redis) && configuration.GetValue("Realtime:RedisBackplane", true))
        {
            signalR.AddStackExchangeRedis(redis + ",abortConnect=false", options =>
            {
                options.Configuration.ChannelPrefix = RedisChannel.Literal("portal");
            });
        }
        services.AddSingleton<IRealtimePublisher, SignalRPublisher>();
        return services;
    }

    public static void MapPortalRealtime(this WebApplication app)
    {
        // The connection is closed when its token expires; the browser reconnects with a fresh one.
        app.MapHub<RealtimeHub>(RealtimeHub.Path, options =>
        {
            options.CloseOnAuthenticationExpiration = true;
        });
    }
}
