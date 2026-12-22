using Portal.Api.Middlewares;
using BuildingBlocks.Middlewares;
using Hangfire;
using Serilog;
using BuildingBlocks.StartupRegistrations;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Portal.Api.Extensions;
using Portal.Application.Options;
using Portal.Application.ServiceRegistration;
using Portal.Infrastructure.Jobs;
using Portal.Infrastructure.Persistence;
using Portal.Infrastructure.Seeding;
using Portal.Infrastructure.ServiceRegistration;

var builder = WebApplication.CreateBuilder(args);
// Only appsettings.json + environment variables; secrets (Jwt__Key, ConnectionStrings__Default) come from the environment.
builder.Configuration.Sources.Clear();
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false).AddEnvironmentVariables();
builder.Host.UseLogging("Portal.Api");

builder.Services.AddPortalControllers();
builder.Services.AddPortalRealtime(builder.Configuration);
builder.Services.AddPortalLocalization();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRedisCaching(builder.Configuration);
builder.Services.AddCorsLayer(builder.Configuration);
builder.Services.AddPortalAuthentication(builder.Configuration);
builder.Services.AddPortalRateLimiting(builder.Configuration);
builder.Services.AddPortalSwagger(builder.Configuration);
builder.Services.AddPortalTelemetry(builder.Configuration);
builder.Services.AddHealthChecks();

// Background jobs run inside the API (Hangfire server). Set Hangfire:ServerEnabled=false to move them to a separate worker later.
if (builder.Configuration.GetValue("Hangfire:ServerEnabled", true))
{
    builder.Services.AddHangfireServer(options =>
    {
        options.WorkerCount = builder.Configuration.GetValue("Hangfire:WorkerCount", 4);
    });
}

// Behind a reverse proxy the client address and scheme arrive in X-Forwarded-* headers. They are only trusted when the
// deployment says so (Proxy:TrustForwardedHeaders), otherwise anybody could forge their IP for rate limiting and audit.
if (builder.Configuration.GetValue("Proxy:TrustForwardedHeaders", false))
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (builder.Configuration.GetValue("Proxy:TrustForwardedHeaders", false))
{
    app.UseForwardedHeaders();
}
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Order matters: TraceId -> Exception -> Localization -> CORS -> RateLimiter -> AuthN -> AuthZ.
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<TraceIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (context, _, ex) =>
        ex is null && context.Request.Path.StartsWithSegments("/health")
            ? Serilog.Events.LogEventLevel.Debug
            : Serilog.Events.LogEventLevel.Information;
});
app.UseMiddleware<ExceptionMiddleware>();
app.UseRequestLocalization();
app.UseCorsLayer();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<MaintenanceGuard>();
app.UseAuthorization();
app.UsePortalSwagger();
app.MapHealthChecks("/health");
app.MapControllers();
app.MapPortalRealtime();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Configuration.GetSection(DatabaseOptions.OptionName).Get<DatabaseOptions>()?.MigrateOnStartup ?? true)
    {
        await db.Database.MigrateAsync();
    }
    await scope.ServiceProvider.GetRequiredService<CatalogLoader>().LoadAsync();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    scope.ServiceProvider.RegisterRecurringJobs();
}

await app.RunAsync();

public partial class Program;
