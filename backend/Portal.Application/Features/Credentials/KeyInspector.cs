using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Portal.Application.Features.Credentials;

/// <summary><paramref name="Encrypted"/> is for private keys; null when the block does not tell.</summary>
public record KeyDescription(string Info, string Fingerprint, bool? Encrypted = false);

/// <summary>Reads what a pasted key is and its SHA-256 fingerprint. It never keeps the key.</summary>
public static partial class KeyInspector
{
    public static KeyDescription? PublicKey(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("ssh-", StringComparison.Ordinal) || trimmed.StartsWith("ecdsa-", StringComparison.Ordinal))
        {
            return OpenSsh(trimmed);
        }
        var block = PemBlock().Match(trimmed);
        if (!block.Success)
        {
            return null;
        }
        var label = block.Groups["label"].Value;
        var data = Decode(block.Groups["body"].Value);
        if (data is null)
        {
            return null;
        }
        if (label.StartsWith("PGP PUBLIC", StringComparison.Ordinal))
        {
            return new KeyDescription("PGP", Fingerprint(data));
        }
        if (label is not ("PUBLIC KEY" or "RSA PUBLIC KEY"))
        {
            return null;
        }
        var info = Algorithm(trimmed);
        return info is null ? null : new KeyDescription(info, Fingerprint(data));
    }

    /// <summary>A private key or a certificate pasted as PEM.</summary>
    public static KeyDescription? PrivateKeyOrCertificate(string text)
    {
        var block = PemBlock().Match(text.Trim());
        if (!block.Success)
        {
            return null;
        }
        var label = block.Groups["label"].Value;
        if (!label.EndsWith("PRIVATE KEY", StringComparison.Ordinal) && !label.EndsWith("PRIVATE KEY BLOCK", StringComparison.Ordinal) && label != "CERTIFICATE")
        {
            return null;
        }
        var data = Decode(block.Groups["body"].Value);
        if (data is null)
        {
            return null;
        }
        string info;
        if (label == "CERTIFICATE")
        {
            info = "Certificate";
        }
        else if (label.StartsWith("OPENSSH", StringComparison.Ordinal))
        {
            info = OpenSshPrivateType(data) ?? "OpenSSH";
        }
        else if (label.StartsWith("PGP", StringComparison.Ordinal))
        {
            info = "PGP";
        }
        else
        {
            info = Algorithm(text.Trim()) ?? "PEM";
        }
        return new KeyDescription(info, Fingerprint(data), IsEncrypted(label, block.Groups["body"].Value, data));
    }

    private static bool? IsEncrypted(string label, string body, byte[] data)
    {
        if (label == "CERTIFICATE")
        {
            return false;
        }
        if (label.StartsWith("PGP", StringComparison.Ordinal))
        {
            return null;
        }
        if (label == "ENCRYPTED PRIVATE KEY" || body.Contains("Proc-Type: 4,ENCRYPTED", StringComparison.Ordinal))
        {
            return true;
        }
        if (!label.StartsWith("OPENSSH", StringComparison.Ordinal))
        {
            return false;
        }
        // "openssh-key-v1\0", then the name of the cipher; "none" for a key without a passphrase.
        var offset = "openssh-key-v1\0".Length;
        var cipher = ReadString(data, ref offset);
        return cipher is null ? null : Encoding.ASCII.GetString(cipher) != "none";
    }

    private static KeyDescription? OpenSsh(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return null;
        }
        var blob = Decode(parts[1]);
        if (blob is null)
        {
            return null;
        }
        var offset = 0;
        var type = ReadString(blob, ref offset);
        if (type is null || Encoding.ASCII.GetString(type) != parts[0])
        {
            return null;
        }
        var info = SshName(parts[0]);
        if (parts[0] == "ssh-rsa")
        {
            ReadString(blob, ref offset);
            var modulus = ReadString(blob, ref offset);
            if (modulus is null)
            {
                return null;
            }
            info = $"RSA {modulus.SkipWhile(b => b == 0).Count() * 8}";
        }
        return new KeyDescription(info, Fingerprint(blob));
    }

    private static string SshName(string type)
    {
        if (type == "ssh-ed25519")
        {
            return "ED25519";
        }
        return type.StartsWith("ecdsa-", StringComparison.Ordinal) ? "ECDSA" : type.ToUpperInvariant();
    }

    // The key type of an unencrypted or encrypted OpenSSH private key is inside its public part.
    private static string? OpenSshPrivateType(byte[] data)
    {
        var text = Encoding.ASCII.GetString(data);
        foreach (var (marker, name) in new[] { ("ssh-ed25519", "ED25519"), ("ssh-rsa", "RSA"), ("ecdsa-sha2", "ECDSA") })
        {
            if (text.Contains(marker, StringComparison.Ordinal))
            {
                return name;
            }
        }
        return null;
    }

    private static string? Algorithm(string pem)
    {
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            return $"RSA {rsa.KeySize}";
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            // Not an RSA key; try elliptic curve.
        }
        try
        {
            using var ec = ECDsa.Create();
            ec.ImportFromPem(pem);
            return $"ECDSA P-{ec.KeySize}";
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            return null;
        }
    }

    private static byte[]? ReadString(byte[] data, ref int offset)
    {
        if (offset + 4 > data.Length)
        {
            return null;
        }
        var length = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        offset += 4;
        if (length < 0 || length > data.Length - offset)
        {
            return null;
        }
        var result = data[offset..(offset + length)];
        offset += length;
        return result;
    }

    private static byte[]? Decode(string base64)
    {
        // Armoured PGP blocks carry headers and a checksum line around the data.
        var body = string.Concat(base64.Split('\n').Select(l => l.Trim()).Where(l => !l.Contains(':') && !l.StartsWith('=')));
        var buffer = new byte[body.Length];
        return Convert.TryFromBase64String(body, buffer, out var written) && written > 0 ? buffer[..written] : null;
    }

    private static string Fingerprint(byte[] data)
    {
        return "SHA256:" + Convert.ToBase64String(SHA256.HashData(data)).TrimEnd('=');
    }

    [GeneratedRegex(@"\A-----BEGIN (?<label>[A-Z0-9 ]+)-----\r?\n(?<body>[\s\S]+?)\r?\n-----END \k<label>-----")]
    private static partial Regex PemBlock();
}
