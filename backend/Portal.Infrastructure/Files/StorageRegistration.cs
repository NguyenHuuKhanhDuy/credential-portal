using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Files;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Files;

public static class StorageRegistration
{
    /// <summary>Registers every provider; the one named by Storage:Provider becomes IFileStorage.</summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<StorageOptions>, StorageOptionsValidator>();
        services.AddSingleton<LocalFileStorage>();
        services.AddSingleton<S3FileStorage>();
        services.AddSingleton<AzureBlobFileStorage>();
        services.AddSingleton<IFileStorage>(sp =>
        {
            switch (sp.GetRequiredService<IOptions<StorageOptions>>().Value.Provider)
            {
                case StorageProvider.S3:
                    return sp.GetRequiredService<S3FileStorage>();
                case StorageProvider.AzureBlob:
                    return sp.GetRequiredService<AzureBlobFileStorage>();
                default:
                    return sp.GetRequiredService<LocalFileStorage>();
            }
        });
        services.AddScoped<ImageStore>();
        return services;
    }
}

/// <summary>Fails the start when the chosen provider is missing a setting, so a bad setup is never discovered by a failed upload.</summary>
public class StorageOptionsValidator : IValidateOptions<StorageOptions>
{
    public ValidateOptionsResult Validate(string? name, StorageOptions options)
    {
        var missing = MissingSetting(options);
        if (missing is not null)
        {
            return ValidateOptionsResult.Fail($"Storage:Provider is {options.Provider} but {missing} is not set (use the environment variable, e.g. {missing.Replace(":", "__")}).");
        }

        return ValidateOptionsResult.Success;
    }

    private static string? MissingSetting(StorageOptions options)
    {
        switch (options.Provider)
        {
            case StorageProvider.S3:
                if (string.IsNullOrWhiteSpace(options.S3.Bucket))
                {
                    return "Storage:S3:Bucket";
                }

                if (string.IsNullOrWhiteSpace(options.S3.Region) && string.IsNullOrWhiteSpace(options.S3.ServiceUrl))
                {
                    return "Storage:S3:Region";
                }

                // Either both keys or neither.
                if (string.IsNullOrWhiteSpace(options.S3.AccessKey) != string.IsNullOrWhiteSpace(options.S3.SecretKey))
                {
                    return string.IsNullOrWhiteSpace(options.S3.AccessKey) ? "Storage:S3:AccessKey" : "Storage:S3:SecretKey";
                }

                return null;
            case StorageProvider.AzureBlob:
                if (string.IsNullOrWhiteSpace(options.Azure.ConnectionString))
                {
                    return "Storage:Azure:ConnectionString";
                }

                return string.IsNullOrWhiteSpace(options.Azure.Container) ? "Storage:Azure:Container" : null;
            default:
                return string.IsNullOrWhiteSpace(options.Local.Path) ? "Storage:Local:Path" : null;
        }
    }
}
