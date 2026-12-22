using System.Net;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Files;

/// <summary>Amazon S3 and anything that speaks its API: Cloudflare R2, MinIO, DigitalOcean Spaces, Google Cloud Storage (interoperability keys).</summary>
public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly S3ProviderOptions _options;
    private readonly AmazonS3Client _client;

    public S3FileStorage(IOptions<StorageOptions> options)
    {
        _options = options.Value.S3;
        var config = new AmazonS3Config
        {
            ForcePathStyle = _options.ForcePathStyle,
            // Several S3-compatible services reject the newer default checksums.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };
        if (string.IsNullOrWhiteSpace(_options.ServiceUrl))
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(_options.Region);
        }
        else
        {
            config.ServiceURL = _options.ServiceUrl;
            if (!string.IsNullOrWhiteSpace(_options.Region))
            {
                config.AuthenticationRegion = _options.Region;
            }
        }

        // Without keys the SDK uses the machine's own identity (IAM role, environment, profile).
        _client = string.IsNullOrWhiteSpace(_options.AccessKey)
            ? new AmazonS3Client(config)
            : new AmazonS3Client(new BasicAWSCredentials(_options.AccessKey, _options.SecretKey), config);
    }

    public async Task SaveAsync(string key, byte[] content, string contentType, CancellationToken ct = default)
    {
        using var stream = new MemoryStream(content);
        var request = new PutObjectRequest { BucketName = _options.Bucket, Key = key, InputStream = stream, ContentType = contentType };
        // R2 does not accept signed chunked uploads; skipping the payload signature is only allowed over HTTPS.
        if (_options.ServiceUrl?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true)
        {
            request.DisablePayloadSigning = true;
        }

        await _client.PutObjectAsync(request, ct);
    }

    public async Task<StoredFile?> OpenAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var reply = await _client.GetObjectAsync(_options.Bucket, key, ct);
            return new StoredFile(reply.ResponseStream, reply.Headers.ContentType);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        await _client.DeleteObjectAsync(_options.Bucket, key, ct);
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}
