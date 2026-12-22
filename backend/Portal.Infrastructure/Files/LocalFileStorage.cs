using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Files;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Files;

/// <summary>Files on the server's own disk. Fine for one instance; with several, use a shared volume or a cloud provider.</summary>
public class LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment) : IFileStorage
{
    public async Task SaveAsync(string key, byte[] content, string contentType, CancellationToken ct = default)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, ct);
    }

    public Task<StoredFile?> OpenAsync(string key, CancellationToken ct = default)
    {
        var path = PathOf(key);
        if (!File.Exists(path))
        {
            return Task.FromResult<StoredFile?>(null);
        }

        return Task.FromResult<StoredFile?>(new StoredFile(File.OpenRead(path), FileKeys.ContentType(key)));
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var path = PathOf(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        if (!FileKeys.IsValid(key))
        {
            throw new ArgumentException("Not a storage key.", nameof(key));
        }

        var root = Path.GetFullPath(options.Value.Local.Path, environment.ContentRootPath);
        return Path.Combine(root, key);
    }
}
