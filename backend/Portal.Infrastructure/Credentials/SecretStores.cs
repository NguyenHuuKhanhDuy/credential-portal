using Azure;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Credentials;

/// <summary>One vault secret per secret field. The API signs in with DefaultAzureCredential.</summary>
public class KeyVaultSecretStore(IOptions<CredentialOptions> options) : ISecretStore
{
    private readonly Lazy<SecretClient> _client = new(() => new SecretClient(new Uri(options.Value.KeyVaultUri), new DefaultAzureCredential()));

    public async Task SetAsync(string name, string value, CancellationToken ct = default)
    {
        await _client.Value.SetSecretAsync(name, value, ct);
    }

    public async Task<string?> GetAsync(string name, CancellationToken ct = default)
    {
        try
        {
            var secret = await _client.Value.GetSecretAsync(name, cancellationToken: ct);
            return secret.Value.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string name, CancellationToken ct = default)
    {
        try
        {
            await _client.Value.StartDeleteSecretAsync(name, ct);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Already gone.
        }
    }
}

/// <summary>
/// Development only: secrets encrypted in the database. It works in its own scope so it never saves the caller's
/// pending changes.
/// </summary>
public class DatabaseSecretStore(IServiceScopeFactory scopes, ISecretCipher cipher, TimeProvider time) : ISecretStore
{
    private const string Purpose = "credential-secret";

    public async Task SetAsync(string name, string value, CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.CredentialSecrets.FirstOrDefaultAsync(s => s.Name == name, ct);
        if (row is null)
        {
            row = new CredentialSecret { Name = name, CreatedAt = time.GetUtcNow().UtcDateTime };
            db.CredentialSecrets.Add(row);
        }
        row.Cipher = cipher.Encrypt(value, Purpose);
        await db.SaveChangesAsync(ct);
    }

    public async Task<string?> GetAsync(string name, CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.CredentialSecrets.AsNoTracking().FirstOrDefaultAsync(s => s.Name == name, ct);
        return row is null ? null : cipher.Decrypt(row.Cipher, Purpose);
    }

    public async Task DeleteAsync(string name, CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.CredentialSecrets.Where(s => s.Name == name).ExecuteDeleteAsync(ct);
    }
}
