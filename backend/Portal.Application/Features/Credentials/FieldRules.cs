using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildingBlocks.Localization;
using BuildingBlocks.Validation;
using Portal.Application.Features.Credentials.Services;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials;

/// <summary>A value as sent by the browser: text, or a file as base64.</summary>
public class FieldInput
{
    public string Key { get; set; } = string.Empty;
    public string? Text { get; set; }

    /// <summary>Private keys only: the passphrase of an encrypted key. It is kept, not checked.</summary>
    public string? Passphrase { get; set; }

    public string? FileName { get; set; }
    public string? FileBase64 { get; set; }
}

/// <summary>The rules of a set of fields and of the values given to them.</summary>
public static partial class FieldRules
{
    public static ValidationError Error(string field, ErrorCode code)
    {
        var name = code.ToString();
        return new ValidationError { Field = field, ErrorMessageCode = name, ErrorMessage = LocalizationAccessor.Current?.Localize(name) ?? name };
    }

    /// <summary>Trims the specs and applies the rules that follow from the type.</summary>
    public static List<CredentialFieldSpec> Normalize(IEnumerable<CredentialFieldSpec> specs)
    {
        var result = new List<CredentialFieldSpec>();
        foreach (var spec in specs)
        {
            var type = spec.Type;
            var text = type is CredentialFieldType.Text or CredentialFieldType.Multiline or CredentialFieldType.Secret;
            result.Add(new CredentialFieldSpec
            {
                Label = spec.Label?.Trim() ?? string.Empty,
                Key = spec.Key?.Trim() ?? string.Empty,
                Type = type,
                Required = spec.Required,
                Secret = type is CredentialFieldType.Secret or CredentialFieldType.PrivateKey || (spec.Secret && type != CredentialFieldType.PublicKey),
                Hint = string.IsNullOrWhiteSpace(spec.Hint) ? null : spec.Hint.Trim(),
                MaxLength = text ? spec.MaxLength : null,
                Min = type == CredentialFieldType.Number ? spec.Min : null,
                Max = type == CredentialFieldType.Number ? spec.Max : null,
                NumberFormat = type == CredentialFieldType.Number ? spec.NumberFormat : CredentialNumberFormat.Integer,
                DecimalPlaces = type == CredentialFieldType.Number && spec.NumberFormat == CredentialNumberFormat.Decimal ? spec.DecimalPlaces ?? CredentialLimits.DefaultDecimalPlaces : null,
                Options = type == CredentialFieldType.Choice ? (spec.Options ?? []).Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().ToList() : null,
                Extensions = type == CredentialFieldType.File ? spec.Extensions?.Select(e => e.Trim().ToLowerInvariant()).Where(e => e.Length > 0).Distinct().ToList() : null,
                MaxSizeMb = type == CredentialFieldType.File ? spec.MaxSizeMb : null,
            });
        }
        return result;
    }

    public static List<ValidationError> CheckSpecs(IReadOnlyList<CredentialFieldSpec> specs, CredentialSettings settings)
    {
        var errors = new List<ValidationError>();
        if (specs.Count == 0)
        {
            errors.Add(Error("fields", ErrorCode.FIELD_REQUIRED));
            return errors;
        }
        if (specs.Count > CredentialLimits.MaxFields || specs.Count(s => s.Type == CredentialFieldType.File) > CredentialLimits.MaxFilesPerLink)
        {
            errors.Add(Error("fields", ErrorCode.CRED_TOO_MANY_FIELDS));
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < specs.Count; i++)
        {
            var spec = specs[i];
            var path = $"fields.{i}";
            CheckText(errors, $"{path}.label", spec.Label, 200, true);
            CheckText(errors, $"{path}.hint", spec.Hint, 500, false);
            if (spec.Key.Length == 0)
            {
                errors.Add(Error($"{path}.key", ErrorCode.FIELD_REQUIRED));
            }
            else if (!KeyPattern().IsMatch(spec.Key))
            {
                errors.Add(Error($"{path}.key", ErrorCode.FIELD_INVALID));
            }
            else if (!keys.Add(spec.Key))
            {
                errors.Add(Error($"{path}.key", ErrorCode.CRED_FIELD_KEY_DUPLICATE));
            }
            if (!Enum.IsDefined(spec.Type))
            {
                errors.Add(Error($"{path}.type", ErrorCode.FIELD_INVALID));
            }
            if (spec.MaxLength is < 1 or > 20_000)
            {
                errors.Add(Error($"{path}.maxLength", ErrorCode.FIELD_INVALID));
            }
            if (spec.Min > spec.Max)
            {
                errors.Add(Error($"{path}.max", ErrorCode.FIELD_INVALID));
            }
            if (!Enum.IsDefined(spec.NumberFormat))
            {
                errors.Add(Error($"{path}.numberFormat", ErrorCode.FIELD_INVALID));
            }
            if (spec.DecimalPlaces is < 0 or > CredentialLimits.MaxDecimalPlaces)
            {
                errors.Add(Error($"{path}.decimalPlaces", ErrorCode.FIELD_INVALID));
            }
            if (spec.Type == CredentialFieldType.Number && spec.NumberFormat == CredentialNumberFormat.Integer)
            {
                if (spec.Min is { } min && decimal.Truncate(min) != min)
                {
                    errors.Add(Error($"{path}.min", ErrorCode.FIELD_INVALID));
                }
                if (spec.Max is { } max && decimal.Truncate(max) != max)
                {
                    errors.Add(Error($"{path}.max", ErrorCode.FIELD_INVALID));
                }
            }
            if (spec.Type == CredentialFieldType.Choice && (spec.Options is null || spec.Options.Count == 0 || spec.Options.Count > 50 || spec.Options.Any(o => o.Length > 200)))
            {
                errors.Add(Error($"{path}.options", ErrorCode.FIELD_INVALID));
            }
            if (spec.Extensions is { } extensions && extensions.Any(e => !settings.FileExtensions.Contains(e)))
            {
                errors.Add(Error($"{path}.extensions", ErrorCode.CRED_FILE_NOT_ALLOWED));
            }
            if (spec.MaxSizeMb is { } size && (size < 1 || size > settings.MaxFileMb))
            {
                errors.Add(Error($"{path}.maxSizeMb", ErrorCode.FIELD_INVALID));
            }
        }
        return errors;
    }

    /// <summary>
    /// Checks the values against the fields. Errors are reported as values.{key}. Fields without a value are left out;
    /// a required one is an error.
    /// </summary>
    public static (Dictionary<string, FieldValue> Values, List<ValidationError> Errors) CheckValues(IReadOnlyList<CredentialFieldSpec> specs, IReadOnlyList<FieldInput> inputs, CredentialSettings settings)
    {
        var values = new Dictionary<string, FieldValue>();
        var errors = new List<ValidationError>();
        foreach (var spec in specs)
        {
            var path = $"values.{spec.Key}";
            var input = inputs.FirstOrDefault(x => x.Key == spec.Key);
            var empty = spec.Type == CredentialFieldType.File ? string.IsNullOrEmpty(input?.FileBase64) : string.IsNullOrWhiteSpace(input?.Text);
            if (empty)
            {
                if (spec.Required)
                {
                    errors.Add(Error(path, ErrorCode.FIELD_REQUIRED));
                }
                continue;
            }

            var (value, error) = spec.Type == CredentialFieldType.File ? CheckFile(spec, input!, settings) : CheckValue(spec, input!.Text!);
            if (error is { } code)
            {
                errors.Add(Error(path, code));
            }
            else if (spec.Type == CredentialFieldType.PrivateKey)
            {
                var (withPassphrase, passphraseError) = AddPassphrase(value!, input!);
                if (passphraseError is { } problem)
                {
                    errors.Add(Error(path, problem));
                }
                else
                {
                    values[spec.Key] = withPassphrase;
                }
            }
            else
            {
                values[spec.Key] = value!;
            }
        }
        return (values, errors);
    }

    private static (FieldValue Value, ErrorCode? Error) AddPassphrase(FieldValue value, FieldInput input)
    {
        // A PGP block does not say whether it is encrypted, so its passphrase is optional.
        var key = KeyInspector.PrivateKeyOrCertificate(value.Text!)!;
        if (key.Encrypted == false)
        {
            return (value, null);
        }
        if (string.IsNullOrEmpty(input.Passphrase))
        {
            return (value, key.Encrypted == true ? ErrorCode.CRED_KEY_PASSPHRASE_REQUIRED : null);
        }
        if (input.Passphrase.Length > CredentialLimits.MaxPassphraseLength)
        {
            return (value, ErrorCode.FIELD_TOO_LONG);
        }
        return (value with { Passphrase = input.Passphrase }, null);
    }

    private static (FieldValue? Value, ErrorCode? Error) CheckNumber(CredentialFieldSpec spec, string text)
    {
        var integer = spec.NumberFormat == CredentialNumberFormat.Integer;
        var match = NumberPattern().Match(text);
        if (!match.Success || (integer && match.Groups["fraction"].Success))
        {
            return (null, ErrorCode.FIELD_INVALID);
        }
        if (!integer && match.Groups["fraction"].Length > (spec.DecimalPlaces ?? CredentialLimits.DefaultDecimalPlaces))
        {
            return (null, ErrorCode.CRED_TOO_MANY_DECIMALS);
        }
        var parsed = decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number);
        if (!parsed || Math.Abs(number) >= CredentialLimits.NumberCeiling || number < spec.Min || number > spec.Max)
        {
            return (null, ErrorCode.FIELD_INVALID);
        }
        return (new FieldValue(NumberText(number), Number: number), null);
    }

    /// <summary>The one written form of a number: a dot, no trailing zeros.</summary>
    public static string NumberText(decimal number)
    {
        return number.ToString("0.######", CultureInfo.InvariantCulture);
    }

    private static int DefaultLength(CredentialFieldType type)
    {
        switch (type)
        {
            case CredentialFieldType.Secret:
                return 512;
            case CredentialFieldType.Multiline:
                return 4000;
            case CredentialFieldType.PublicKey:
                return 8000;
            case CredentialFieldType.PrivateKey:
            case CredentialFieldType.Json:
                return 16000;
            case CredentialFieldType.Url:
                return 2000;
            default:
                return 255;
        }
    }

    private static (FieldValue? Value, ErrorCode? Error) CheckValue(CredentialFieldSpec spec, string raw)
    {
        // Secrets are kept exactly as typed; everything else loses surrounding spaces.
        var text = spec.Type == CredentialFieldType.Secret ? raw : raw.Trim();
        if (text.Length > (spec.MaxLength ?? DefaultLength(spec.Type)))
        {
            return (null, ErrorCode.FIELD_TOO_LONG);
        }

        switch (spec.Type)
        {
            case CredentialFieldType.Number:
                return CheckNumber(spec, text);
            case CredentialFieldType.Email:
                if (!MailAddress.TryCreate(text, out var address) || address.Address != text || !address.Host.Contains('.'))
                {
                    return (null, ErrorCode.FIELD_EMAIL_INVALID);
                }
                break;
            case CredentialFieldType.Url:
                if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return (null, ErrorCode.FIELD_INVALID);
                }
                if (uri.Scheme != Uri.UriSchemeHttps)
                {
                    return (null, ErrorCode.CRED_URL_HTTPS_REQUIRED);
                }
                break;
            case CredentialFieldType.Choice:
                if (spec.Options is null || !spec.Options.Contains(text))
                {
                    return (null, ErrorCode.FIELD_INVALID);
                }
                break;
            case CredentialFieldType.Json:
                try
                {
                    using var _ = JsonDocument.Parse(text);
                }
                catch (JsonException)
                {
                    return (null, ErrorCode.FIELD_INVALID);
                }
                break;
            case CredentialFieldType.PublicKey:
                var publicKey = KeyInspector.PublicKey(text);
                if (publicKey is null)
                {
                    return (null, ErrorCode.CRED_PUBLIC_KEY_INVALID);
                }
                return (new FieldValue(text, Fingerprint: publicKey.Fingerprint, KeyInfo: publicKey.Info), null);
            case CredentialFieldType.PrivateKey:
                var privateKey = KeyInspector.PrivateKeyOrCertificate(text);
                if (privateKey is null)
                {
                    var isPublic = KeyInspector.PublicKey(text) is not null;
                    return (null, isPublic ? ErrorCode.CRED_PRIVATE_KEY_IS_PUBLIC : ErrorCode.CRED_PRIVATE_KEY_INVALID);
                }
                return (new FieldValue(text, Fingerprint: privateKey.Fingerprint, KeyInfo: privateKey.Info), null);
        }
        return (new FieldValue(text), null);
    }

    private static (FieldValue? Value, ErrorCode? Error) CheckFile(CredentialFieldSpec spec, FieldInput input, CredentialSettings settings)
    {
        var name = Path.GetFileName(input.FileName ?? string.Empty).Trim();
        if (name.Length == 0 || name.Length > 200)
        {
            return (null, ErrorCode.FIELD_INVALID);
        }
        var extensions = spec.Extensions is { Count: > 0 } ? spec.Extensions : settings.FileExtensions;
        if (!extensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
        {
            return (null, ErrorCode.CRED_FILE_NOT_ALLOWED);
        }
        var limit = Math.Min(spec.MaxSizeMb ?? settings.MaxFileMb, settings.MaxFileMb) * 1024L * 1024L;
        var base64 = input.FileBase64!;
        if (base64.Length / 4L * 3L > limit + 2)
        {
            return (null, ErrorCode.CRED_FILE_TOO_LARGE);
        }
        var buffer = new byte[base64.Length / 4 * 3 + 3];
        if (!Convert.TryFromBase64String(base64, buffer, out var written) || written == 0)
        {
            return (null, ErrorCode.FIELD_INVALID);
        }
        if (written > limit)
        {
            return (null, ErrorCode.CRED_FILE_TOO_LARGE);
        }
        return (new FieldValue(null, buffer[..written], name), null);
    }

    private static void CheckText(List<ValidationError> errors, string path, string? value, int max, bool required)
    {
        if (required && string.IsNullOrEmpty(value))
        {
            errors.Add(Error(path, ErrorCode.FIELD_REQUIRED));
        }
        else if (value is not null && value.Length > max)
        {
            errors.Add(Error(path, ErrorCode.FIELD_TOO_LONG));
        }
    }

    [GeneratedRegex(@"^-?[0-9]+([.,](?<fraction>[0-9]+))?\z")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"^[a-z][a-z0-9_]{0,39}\z")]
    private static partial Regex KeyPattern();
}
