using BuildingBlocks.Extensions;
using Hangfire;
using Microsoft.AspNetCore.DataProtection;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Infrastructure.Credentials;
using Portal.Infrastructure.Email;
using Portal.Infrastructure.Email.Providers;
using Portal.Infrastructure.Files;
using Portal.Infrastructure.Jobs;
using Portal.Infrastructure.Persistence;
using Portal.Infrastructure.Persistence.Interceptors;
using Portal.Infrastructure.Repositories;
using Portal.Infrastructure.Seeding;
using Portal.Infrastructure.Services;

namespace Portal.Infrastructure.ServiceRegistration;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AppOptions>().Bind(configuration.GetSection(AppOptions.OptionName));
        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.OptionName));
        services.AddOptions<MaintenanceOptions>().Bind(configuration.GetSection(MaintenanceOptions.OptionName));
        services.AddOptions<SeedOptions>().Bind(configuration.GetSection(SeedOptions.OptionName));
        services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.OptionName)).ValidateOnStart();
        services.AddEmailProviders();
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.OptionName)).ValidateOnStart();
        services.AddFileStorage();
        services.AddOptions<JobsOptions>().Bind(configuration.GetSection(JobsOptions.OptionName));
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.OptionName));
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.OptionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Key) && o.Key.Length >= 32, "Jwt:Key must be set (>= 32 chars) via environment variable Jwt__Key")
            .ValidateOnStart();

        services.AddOptions<EncryptionOptions>().Bind(configuration.GetSection(EncryptionOptions.OptionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Key) && o.Key.Length >= 32, "Encryption:Key must be set (>= 32 chars) via environment variable Encryption__Key")
            .ValidateOnStart();

        services.AddCredentials(configuration);

        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<VersionSaveChangesInterceptor>();

        var cs = configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is required");
        services.AddDbContext<AppDbContext>((sp, o) => o
            .UseNpgsql(cs, n => n.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName).MigrationsHistoryTable(DatabaseSchema.MigrationsHistoryTable, DatabaseSchema.Name))
            .AddInterceptors(sp.GetRequiredService<VersionSaveChangesInterceptor>(), sp.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.AddIdentityCore<AppUser>(o =>
            {
                var auth = configuration.GetOptions<AuthOptions>(AuthOptions.OptionName);
                o.Password.RequiredLength = 8;
                o.Password.RequireUppercase = o.Password.RequireLowercase = o.Password.RequireDigit = false;
                o.Password.RequireNonAlphanumeric = false;
                o.User.RequireUniqueEmail = true;
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = auth.MaxFailedAttempts;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(auth.LockoutMinutes);
                o.Tokens.AuthenticatorTokenProvider = TokenOptions.DefaultAuthenticatorProvider;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddUserStore<EncryptedTokenUserStore>()
            .AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o =>
            o.TokenLifespan = TimeSpan.FromHours(configuration.GetOptions<AuthOptions>(AuthOptions.OptionName).ResetTokenHours));
        // Reset tokens are protected with Encryption:Key. This registration replaces the framework's key ring provider.
        services.AddSingleton<ISecretCipher, AesSecretCipher>();
        services.AddSingleton<IDataProtectionProvider, CipherDataProtectionProvider>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IPermissionVersionService, PermissionVersionService>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddMemoryCache();
        services.AddScoped<IUserNotifier, UserNotifier>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IPasswordValidator<AppUser>, SettingsPasswordValidator>();
        services.AddSingleton<IInvitationTokenService, InvitationTokenService>();
        services.AddScoped<IEmailTemplateRenderer, EmailTemplateRenderer>();
        services.AddScoped<CatalogLoader>();
        services.AddScoped<DatabaseSeeder>();
        services.AddScoped<EmailJobs>();
        services.AddScoped<CleanupJobs>();
        services.AddScoped<ExportJobs>();
        services.AddScoped<CredentialJobs>();

        services.AddHangfire(c => c
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(cs), new PostgreSqlStorageOptions { SchemaName = "hangfire" }));
        services.AddScoped<IEmailJobScheduler, HangfireEmailJobScheduler>();
        services.AddScoped<IExportJobScheduler, HangfireExportJobScheduler>();
        return services;
    }
}
