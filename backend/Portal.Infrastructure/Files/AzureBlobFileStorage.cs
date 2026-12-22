using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Files;

/// <summary>Azure Blob Storage. The container must already exist and can stay private: files are served through the API.</summary>
public class AzureBlobFileStorage(IOptions<StorageOptions> options) : IFileStorage
{
    private readonly BlobContainerClient _container = new(options.Value.Azure.ConnectionString, options.Value.Azure.Container);

    public async Task SaveAsync(string key, byte[] content, string contentType, CancellationToken ct = default)
    {
        var upload = new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } };
        await _container.GetBlobClient(key).UploadAsync(BinaryData.FromBytes(content), upload, ct);
    }

    public async Task<StoredFile?> OpenAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var reply = await _container.GetBlobClient(key).DownloadStreamingAsync(cancellationToken: ct);
            return new StoredFile(reply.Value.Content, reply.Value.Details.ContentType);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _container.GetBlobClient(key).DeleteIfExistsAsync(cancellationToken: ct);
    }
}
