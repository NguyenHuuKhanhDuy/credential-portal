using Portal.Domain.Enums;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;

namespace Portal.Application.Common.Files;

/// <summary>The outcome of an image change: the value to put in the database, plus the files to clean up afterwards.</summary>
public record ImageChange(string? Value, string? NewKey, string? OldKey, ErrorCode? Error = null);

/// <summary>
/// Turns the image a client sends (a data URL) into a stored file. The file is written before the database is saved;
/// call CommitAsync after the save succeeds, or RollbackAsync when it does not.
/// </summary>
public class ImageStore(IFileStorage storage, ILogger<ImageStore> logger)
{
    public const int MaxBytes = 250_000;

    public static readonly string[] AvatarTypes = ["image/png", "image/jpeg"];
    public static readonly string[] LogoTypes = ["image/png", "image/svg+xml"];

    public async Task<ImageChange> PrepareAsync(string? current, string? requested, string folder, string[] allowedTypes, CancellationToken ct)
    {
        var oldKey = FileKeys.FromUrl(current);
        if (string.IsNullOrEmpty(requested))
        {
            return new ImageChange(null, null, oldKey);
        }

        // Sent back unchanged.
        if (requested == current)
        {
            return new ImageChange(current, null, null);
        }

        var image = Decode(requested);
        if (image is null || !allowedTypes.Contains(image.Value.ContentType) || !MatchesType(image.Value.Content, image.Value.ContentType))
        {
            return new ImageChange(current, null, null, ErrorCode.FIELD_INVALID);
        }

        if (image.Value.Content.Length > MaxBytes)
        {
            return new ImageChange(current, null, null, ErrorCode.FIELD_TOO_LONG);
        }

        var key = FileKeys.Create(folder, Extension(image.Value.ContentType));
        await storage.SaveAsync(key, image.Value.Content, image.Value.ContentType, ct);
        return new ImageChange(FileKeys.ToUrl(key), key, oldKey);
    }

    public Task CommitAsync(ImageChange? change, CancellationToken ct)
    {
        return TryDeleteAsync(change?.OldKey, ct);
    }

    public Task RollbackAsync(ImageChange? change, CancellationToken ct)
    {
        return TryDeleteAsync(change?.NewKey, ct);
    }

    // A file left behind only costs space, so it must not fail a request whose data is already decided.
    private async Task TryDeleteAsync(string? key, CancellationToken ct)
    {
        if (key is null)
        {
            return;
        }

        try
        {
            await storage.DeleteAsync(key, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not delete the stored file {Key}", key);
        }
    }

    private static (string ContentType, byte[] Content)? Decode(string dataUrl)
    {
        const string marker = ";base64,";
        var split = dataUrl.IndexOf(marker, StringComparison.Ordinal);
        if (!dataUrl.StartsWith("data:", StringComparison.Ordinal) || split < 0)
        {
            return null;
        }

        try
        {
            return (dataUrl[5..split], Convert.FromBase64String(dataUrl[(split + marker.Length)..]));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // The declared type is not trusted: the content has to look like it.
    private static bool MatchesType(byte[] content, string contentType)
    {
        switch (contentType)
        {
            case "image/png":
                return content.AsSpan().StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]);
            case "image/jpeg":
                return content.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);
            case "image/svg+xml":
                return System.Text.Encoding.UTF8.GetString(content).Contains("<svg", StringComparison.OrdinalIgnoreCase);
            default:
                return false;
        }
    }

    private static string Extension(string contentType)
    {
        switch (contentType)
        {
            case "image/png":
                return ".png";
            case "image/jpeg":
                return ".jpg";
            default:
                return ".svg";
        }
    }
}
