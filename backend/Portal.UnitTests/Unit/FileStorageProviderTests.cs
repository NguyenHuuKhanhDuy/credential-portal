using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Portal.Application.Common.Files;
using Portal.Application.Options;
using Portal.Infrastructure.Files;

namespace Portal.UnitTests.Unit;

public class FileStorageProviderTests
{
    private static readonly byte[] Content = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];

    [Theory]
    [InlineData("avatars/../../appsettings.json")]
    [InlineData("other/00000000000000000000000000000000.png")]
    [InlineData("avatars/00000000000000000000000000000000.exe")]
    public void Keys_OutsideTheExpectedShape_AreRefused(string key)
    {
        Assert.False(FileKeys.IsValid(key));
    }

    [Theory]
    [InlineData(StorageProvider.S3)]
    [InlineData(StorageProvider.AzureBlob)]
    public void Start_FailsWhenTheChosenProviderHasNoSettings(StorageProvider provider)
    {
        var result = new StorageOptionsValidator().Validate(null, new StorageOptions { Provider = provider });

        Assert.True(result.Failed);
    }

    /// <summary>Against a stand-in HTTP server: checks what the provider asks for, not a real S3 service.</summary>
    [Fact]
    public async Task S3_SavesReadsAndDeletesByKey()
    {
        using var server = new FakeS3();
        using var storage = new S3FileStorage(Microsoft.Extensions.Options.Options.Create(new StorageOptions
        {
            Provider = StorageProvider.S3,
            S3 = new S3ProviderOptions { Bucket = "portal", ServiceUrl = server.Url, AccessKey = "test", SecretKey = "test", ForcePathStyle = true }
        }));
        var key = FileKeys.Create("avatars", ".png");

        await storage.SaveAsync(key, Content, "image/png");
        var file = await storage.OpenAsync(key);
        Assert.NotNull(file);
        Assert.Equal("image/png", file.ContentType);
        await storage.DeleteAsync(key);

        Assert.Null(await storage.OpenAsync(key));
        Assert.Contains($"PUT /portal/{key}", server.Requests);
        Assert.Contains($"DELETE /portal/{key}", server.Requests);
    }

    /// <summary>Against Azurite, Microsoft's Azure Storage emulator (needs Docker). The account key is the emulator's published one.</summary>
    [Fact]
    public async Task AzureBlob_SavesReadsAndDeletes()
    {
        // A throwaway account for this container only.
        const string account = "portaltest";
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        await using IContainer azurite = new ContainerBuilder("mcr.microsoft.com/azure-storage/azurite:latest")
            .WithEnvironment("AZURITE_ACCOUNTS", $"{account}:{key}")
            .WithCommand("azurite-blob", "--blobHost", "0.0.0.0", "--skipApiVersionCheck")
            .WithPortBinding(10000, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("successfully listens"))
            .Build();
        await azurite.StartAsync();
        var connection = $"DefaultEndpointsProtocol=http;AccountName={account};AccountKey={key};BlobEndpoint=http://{azurite.Hostname}:{azurite.GetMappedPublicPort(10000)}/{account};";
        await new Azure.Storage.Blobs.BlobContainerClient(connection, "portal").CreateAsync();
        var storage = new AzureBlobFileStorage(Microsoft.Extensions.Options.Options.Create(new StorageOptions
        {
            Provider = StorageProvider.AzureBlob,
            Azure = new AzureBlobProviderOptions { ConnectionString = connection, Container = "portal" }
        }));
        var file = FileKeys.Create("logos", ".png");

        await storage.SaveAsync(file, Content, "image/png");
        var stored = await storage.OpenAsync(file);
        Assert.NotNull(stored);
        Assert.Equal("image/png", stored.ContentType);
        using var copy = new MemoryStream();
        await stored.Content.CopyToAsync(copy);
        Assert.Equal(Content, copy.ToArray());
        await storage.DeleteAsync(file);
        Assert.Null(await storage.OpenAsync(file));
    }

    private sealed class FakeS3 : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly ConcurrentDictionary<string, bool> _objects = new();

        public FakeS3()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            Url = $"http://localhost:{port}";
            _listener.Prefixes.Add(Url + "/");
            _listener.Start();
            _ = ServeAsync();
        }

        public string Url { get; }
        public ConcurrentQueue<string> Requests { get; } = new();

        public void Dispose()
        {
            _listener.Close();
        }

        private async Task ServeAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                var path = context.Request.Url!.AbsolutePath;
                var method = context.Request.HttpMethod;
                Requests.Enqueue($"{method} {path}");
                var reply = context.Response;
                if (method == "PUT")
                {
                    await context.Request.InputStream.CopyToAsync(Stream.Null);
                    _objects[path] = true;
                }
                else if (method == "DELETE")
                {
                    _objects.TryRemove(path, out _);
                    reply.StatusCode = 204;
                }
                else if (_objects.ContainsKey(path))
                {
                    reply.ContentType = "image/png";
                    reply.ContentLength64 = Content.Length;
                    await reply.OutputStream.WriteAsync(Content);
                }
                else
                {
                    var body = Encoding.UTF8.GetBytes("<Error><Code>NoSuchKey</Code></Error>");
                    reply.StatusCode = 404;
                    reply.ContentType = "application/xml";
                    await reply.OutputStream.WriteAsync(body);
                }

                reply.Close();
            }
        }
    }
}
