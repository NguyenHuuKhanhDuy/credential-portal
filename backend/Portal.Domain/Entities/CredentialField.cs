using Portal.Domain.Enums;

namespace Portal.Domain.Entities;

/// <summary>What one field asks for. Used by templates, by the create requests and, copied, by every link.</summary>
public class CredentialFieldSpec
{
    public string Label { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public CredentialFieldType Type { get; set; }
    public bool Required { get; set; }

    /// <summary>The value is kept in the secret store. Always on for secrets and private keys.</summary>
    public bool Secret { get; set; }

    public string? Hint { get; set; }
    public int? MaxLength { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }

    /// <summary>Number fields only. Specs stored before this setting read as whole numbers.</summary>
    public CredentialNumberFormat NumberFormat { get; set; } = CredentialNumberFormat.Integer;

    /// <summary>Most digits after the separator, for decimal numbers.</summary>
    public int? DecimalPlaces { get; set; }

    public List<string>? Options { get; set; }
    public List<string>? Extensions { get; set; }
    public int? MaxSizeMb { get; set; }
}

/// <summary>One field of a link, with the value once somebody has given it.</summary>
public class CredentialField
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public int SortOrder { get; set; }
    public CredentialFieldSpec Spec { get; set; } = new();
    public CredentialValue? Value { get; set; }
}

/// <summary>
/// The given value of a field. Secrets are only a name in the secret store; files are only a storage key.
/// Never audited, so a value can not reach the activity log.
/// </summary>
public class CredentialValue
{
    public Guid FieldId { get; set; }
    public string? Text { get; set; }

    /// <summary>Numbers that are not secret are kept here instead of in <see cref="Text"/>.</summary>
    public decimal? NumberValue { get; set; }

    /// <summary>Name in the secret store of the passphrase of an encrypted private key.</summary>
    public string? PassphraseSecretName { get; set; }

    public string? SecretName { get; set; }
    public string? FileKey { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }

    /// <summary>SHA-256 fingerprint of a public or private key.</summary>
    public string? Fingerprint { get; set; }

    /// <summary>Kind of the key, for example "RSA 2048".</summary>
    public string? KeyInfo { get; set; }

    public DateTime SetAt { get; set; }
}
