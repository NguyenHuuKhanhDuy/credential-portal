namespace Portal.Application.Common.Interfaces;

/// <summary>Where secret values live: Azure Key Vault, or the database (encrypted) while developing.</summary>
public interface ISecretStore
{
    Task SetAsync(string name, string value, CancellationToken ct = default);

    Task<string?> GetAsync(string name, CancellationToken ct = default);

    /// <summary>A soft delete: the vault's own policy decides when it is gone for good.</summary>
    Task DeleteAsync(string name, CancellationToken ct = default);
}

/// <summary>Uploaded credential files. They are encrypted before they are stored.</summary>
public interface ICredentialFiles
{
    Task<string> SaveAsync(byte[] content, CancellationToken ct = default);

    Task<byte[]?> ReadAsync(string key, CancellationToken ct = default);

    Task DeleteAsync(string key, CancellationToken ct = default);
}

public interface ICredentialCrypto
{
    string NewNonce();

    /// <summary>The token of a link, the same every time for the same id and nonce.</summary>
    string Token(Guid linkId, string nonce);

    /// <summary>Hash of a random token (link or session).</summary>
    string Hash(string token);

    /// <summary>Keyed hash of a short code (passcode or one-time code) of one link.</summary>
    string HashCode(Guid linkId, string code);

    string NewPasscode();

    string NewOneTimeCode();

    string NewSessionToken();
}
