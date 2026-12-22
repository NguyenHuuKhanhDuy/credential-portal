using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using BuildingBlocks.Extensions;
using BuildingBlocks.Localization;
using BuildingBlocks.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Portal.Api.Authorization;
using Portal.Application.Options;
using Portal.Application.Services;
using Portal.Domain.Enums;

namespace Portal.Api.Extensions;

public static class ServiceExtensions
{
    public static readonly string[] SupportedCultures = ["vi", "en"];

    public static IServiceCollection AddPortalControllers(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            })
            .ConfigureApiBehaviorOptions(o =>
            {
                // Model binding errors (malformed JSON, ...) also return the standard envelope instead of ProblemDetails.
                o.InvalidModelStateResponseFactory = _ =>
                {
                    var code = ErrorCode.VALIDATION_FAILED;
                    return new BadRequestObjectResult(BaseResponseExtension.ErrorEnvelope(code.Localize(), code.Code()));
                };
            });
        return services;
    }

    public static IServiceCollection AddPortalLocalization(this IServiceCollection services)
    {
        var localizer = new ResxAppLocalizer();
        LocalizationAccessor.Current = localizer;
        services.AddSingleton<IAppLocalizer>(localizer);
        services.Configure<RequestLocalizationOptions>(o =>
        {
            o.SetDefaultCulture("vi").AddSupportedCultures(SupportedCultures).AddSupportedUICultures(SupportedCultures);
            o.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
            o.ApplyCurrentCultureToResponseHeaders = true;
        });
        return services;
    }

    public static IServiceCollection AddPortalAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetOptions<JwtOptions>(JwtOptions.OptionName);
        if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be set (>= 32 chars) via environment variable Jwt__Key.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(jwt.ClockSkewSeconds),
                NameClaimType = "name",
                RoleClaimType = "role",
            };
            // A browser cannot set headers on a WebSocket, so the hub alone accepts the token in the query string.
            o.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var token = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    {
                        context.Token = token;
                    }
                    return Task.CompletedTask;
                },
            };
        });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, EnvelopeAuthorizationResultHandler>();
        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddPortalRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var loginLimit = Math.Max(1, configuration.GetValue<int?>("RateLimiting:LoginPerMinute") ?? 10);
        var refreshLimit = Math.Max(1, configuration.GetValue<int?>("RateLimiting:RefreshPerMinute") ?? 30);
        var publicPerIp = Math.Max(1, configuration.GetValue<int?>("RateLimiting:PublicPerMinute") ?? 60);
        var publicPerLink = Math.Max(1, configuration.GetValue<int?>("RateLimiting:PublicPerLinkPerMinute") ?? 30);
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // The partner endpoints are limited twice: per address and per link, so guessing from many places is slow too.
            o.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PublicLimiter(publicPerIp, ctx => "public-ip:" + Ip(ctx)),
                PublicLimiter(publicPerLink, ctx => "public-link:" + LinkKey(ctx)));
            o.AddPolicy("auth-login", ctx => RateLimitPartition.GetFixedWindowLimiter("login:" + Ip(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = loginLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.AddPolicy("auth-refresh", ctx => RateLimitPartition.GetFixedWindowLimiter("refresh:" + Ip(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = refreshLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retry.TotalSeconds).ToString();
                }
                var code = ErrorCode.RATE_LIMITED;
                await context.HttpContext.Response.WriteAsJsonAsync(BaseResponseExtension.ErrorEnvelope(code.Localize(), code.Code()), ct);
            };
        });
        return services;
    }

    private static PartitionedRateLimiter<HttpContext> PublicLimiter(int limit, Func<HttpContext, string> key)
    {
        return PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        {
            if (!ctx.Request.Path.StartsWithSegments("/api/public"))
            {
                return RateLimitPartition.GetNoLimiter(string.Empty);
            }
            return RateLimitPartition.GetFixedWindowLimiter(key(ctx), _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
        });
    }

    /// <summary>A short hash, so the limiter does not keep link tokens in memory.</summary>
    private static string LinkKey(HttpContext ctx)
    {
        var token = ctx.Request.Headers[Controllers.PublicLinksController.TokenHeader].ToString();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)), 0, 8);
    }

    private static string Ip(HttpContext ctx)
    {
        return ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
