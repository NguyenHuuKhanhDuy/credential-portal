namespace Portal.Application.Common.Interfaces;

public record StoredFile(Stream Content, string ContentType);

/// <summary>Where uploaded files live. The provider is chosen by Storage:Provider; callers only know keys such as "avatars/{id}.png".</summary>
public interface IFileStorage
{
    Task SaveAsync(string key, byte[] content, string contentType, CancellationToken ct = default);

    /// <summary>Null when there is no file under the key.</summary>
    Task<StoredFile?> OpenAsync(string key, CancellationToken ct = default);

    /// <summary>Deleting a missing file is not an error.</summary>
    Task DeleteAsync(string key, CancellationToken ct = default);
}
