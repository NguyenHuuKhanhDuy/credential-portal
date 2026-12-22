using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Credentials;

public static class CredentialRegistration
{
    public static IServiceCollection AddCredentials(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<CredentialOptions>, CredentialOptionsValidator>();
        services.AddOptions<CredentialOptions>().Bind(configuration.GetSection(CredentialOptions.OptionName)).ValidateOnStart();
        services.AddSingleton<ICredentialCrypto, CredentialCrypto>();
        services.AddSingleton<KeyVaultSecretStore>();
        services.AddSingleton<DatabaseSecretStore>();
        services.AddSingleton<ISecretStore>(sp =>
        {
            if (sp.GetRequiredService<IOptions<CredentialOptions>>().Value.SecretStore == CredentialSecretStore.AzureKeyVault)
            {
                return sp.GetRequiredService<KeyVaultSecretStore>();
            }
            return sp.GetRequiredService<DatabaseSecretStore>();
        });
        services.AddSingleton<ICredentialFiles, CredentialFileStorage>();
        return services;
    }
}

/// <summary>Fails the start on a setup that would keep secrets in the wrong place.</summary>
public class CredentialOptionsValidator(IHostEnvironment environment) : IValidateOptions<CredentialOptions>
{
    public ValidateOptionsResult Validate(string? name, CredentialOptions options)
    {
        if (options.SecretStore == CredentialSecretStore.AzureKeyVault)
        {
            if (!Uri.TryCreate(options.KeyVaultUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                return ValidateOptionsResult.Fail("Credentials:KeyVaultUri must be the https address of the vault (Credentials__KeyVaultUri).");
            }
        }
        else if (environment.IsProduction())
        {
            return ValidateOptionsResult.Fail("Credentials:SecretStore Database is for development only. Set Credentials__SecretStore=AzureKeyVault in Production.");
        }
        return ValidateOptionsResult.Success;
    }
}
