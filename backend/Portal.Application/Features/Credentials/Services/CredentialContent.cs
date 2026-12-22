using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;

namespace Portal.Application.Features.Credentials.Services;

/// <summary>Writes and deletes the values of a link, wherever each one lives.</summary>
public class CredentialContent(IUnitOfWork uow, ISecretStore secrets, ICredentialFiles files, TimeProvider time, ILogger<CredentialContent> logger)
{
    public static string SecretName(Guid linkId, string key)
    {
        return $"cred-{linkId:N}-{key.Replace('_', '-')}";
    }

    public static string PassphraseName(Guid linkId, string key)
    {
        // A prefix of its own: no field key can produce the same name.
        return $"credpass-{linkId:N}-{key.Replace('_', '-')}";
    }

    /// <summary>A value kept in the database as it is shown; null for secrets and files.</summary>
    public static string? StoredText(CredentialValue value)
    {
        return value.NumberValue is { } number ? FieldRules.NumberText(number) : value.Text;
    }

    /// <summary>Stores one value and adds its row; the caller saves.</summary>
    public async Task StoreAsync(CredentialField field, FieldValue value, CancellationToken ct)
    {
        var row = new CredentialValue { FieldId = field.Id, SetAt = time.GetUtcNow().UtcDateTime, Fingerprint = value.Fingerprint, KeyInfo = value.KeyInfo };
        if (value.File is not null)
        {
            row.FileKey = await files.SaveAsync(value.File, ct);
            row.FileName = value.FileName;
            row.FileSize = value.File.LongLength;
        }
        else if (field.Spec.Secret)
        {
            var name = SecretName(field.LinkId, field.Spec.Key);
            await secrets.SetAsync(name, value.Text!, ct);
            row.SecretName = name;
        }
        else if (value.Number is not null)
        {
            row.NumberValue = value.Number;
        }
        else
        {
            row.Text = value.Text;
        }
        if (value.Passphrase is not null)
        {
            var name = PassphraseName(field.LinkId, field.Spec.Key);
            await secrets.SetAsync(name, value.Passphrase, ct);
            row.PassphraseSecretName = name;
        }
        uow.CredentialValue.Add(row);
    }

    /// <summary>The plain value of a field, from the database or the secret store; null once it is gone.</summary>
    public async Task<string?> ReadTextAsync(CredentialValue value, CancellationToken ct)
    {
        if (value.SecretName is not null)
        {
            return await secrets.GetAsync(value.SecretName, ct);
        }
        return StoredText(value);
    }

    public async Task<string?> ReadPassphraseAsync(CredentialValue value, CancellationToken ct)
    {
        return value.PassphraseSecretName is null ? null : await secrets.GetAsync(value.PassphraseSecretName, ct);
    }

    public async Task<byte[]?> ReadFileAsync(CredentialValue value, CancellationToken ct)
    {
        return value.FileKey is null ? null : await files.ReadAsync(value.FileKey, ct);
    }

    /// <summary>
    /// Deletes every value of a link for good; field names stay. When a secret or file can not be removed the link is
    /// left unmarked, so the cleanup job tries again.
    /// </summary>
    public async Task DeleteAllAsync(CredentialLink link, CancellationToken ct)
    {
        var values = await uow.CredentialValue.GetAll()
            .Where(v => uow.CredentialField.GetAll().Any(f => f.Id == v.FieldId && f.LinkId == link.Id))
            .ToListAsync(ct);
        var complete = true;
        foreach (var value in values)
        {
            try
            {
                if (value.SecretName is not null)
                {
                    await secrets.DeleteAsync(value.SecretName, ct);
                }
                if (value.PassphraseSecretName is not null)
                {
                    await secrets.DeleteAsync(value.PassphraseSecretName, ct);
                }
                if (value.FileKey is not null)
                {
                    await files.DeleteAsync(value.FileKey, ct);
                }
                uow.CredentialValue.Remove(value);
            }
            catch (Exception ex)
            {
                complete = false;
                logger.LogError(ex, "Could not delete a value of credential link {LinkId}; it will be tried again.", link.Id);
            }
        }
        if (complete)
        {
            link.ContentDeletedAt = time.GetUtcNow().UtcDateTime;
        }
        await uow.SaveChangesAsync(ct);
    }
}

/// <summary>A value that passed validation, ready to store.</summary>
public record FieldValue(string? Text, byte[]? File = null, string? FileName = null, string? Fingerprint = null, string? KeyInfo = null, decimal? Number = null, string? Passphrase = null);
