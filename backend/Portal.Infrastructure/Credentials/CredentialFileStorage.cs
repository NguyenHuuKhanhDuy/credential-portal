using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Files;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Infrastructure.Files;

namespace Portal.Infrastructure.Credentials;

/// <summary>Encrypts credential files and keeps them in the configured storage, in their own container when one is set.</summary>
public class CredentialFileStorage : ICredentialFiles
{
    private const string Purpose = "credential-file";
    private readonly ISecretCipher _cipher;
    private readonly IFileStorage _storage;

    public CredentialFileStorage(ISecretCipher cipher, IFileStorage shared, IOptions<CredentialOptions> options, IOptions<StorageOptions> storage, IHostEnvironment environment)
    {
        _cipher = cipher;
        var container = options.Value.FileContainer;
        _storage = string.IsNullOrWhiteSpace(container) ? shared : Separate(storage.Value, container, environment);
    }

    public async Task<string> SaveAsync(byte[] content, CancellationToken ct = default)
    {
        var key = FileKeys.Create(FileKeys.CredentialFolder, ".bin");
        await _storage.SaveAsync(key, _cipher.Encrypt(content, Purpose), "application/octet-stream", ct);
        return key;
    }

    public async Task<byte[]?> ReadAsync(string key, CancellationToken ct = default)
    {
        var file = await _storage.OpenAsync(key, ct);
        if (file is null)
        {
            return null;
        }
        await using var content = file.Content;
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        return _cipher.Decrypt(buffer.ToArray(), Purpose);
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _storage.DeleteAsync(key, ct);
    }

    private static IFileStorage Separate(StorageOptions source, string container, IHostEnvironment environment)
    {
        var copy = new StorageOptions { Provider = source.Provider };
        switch (source.Provider)
        {
            case StorageProvider.S3:
                copy.S3 = new S3ProviderOptions
                {
                    Bucket = container,
                    Region = source.S3.Region,
                    ServiceUrl = source.S3.ServiceUrl,
                    AccessKey = source.S3.AccessKey,
                    SecretKey = source.S3.SecretKey,
                    ForcePathStyle = source.S3.ForcePathStyle,
                };
                return new S3FileStorage(Options.Create(copy));
            case StorageProvider.AzureBlob:
                copy.Azure = new AzureBlobProviderOptions { ConnectionString = source.Azure.ConnectionString, Container = container };
                return new AzureBlobFileStorage(Options.Create(copy));
            default:
                copy.Local = new LocalStorageOptions { Path = container };
                return new LocalFileStorage(Options.Create(copy), environment);
        }
    }
}
