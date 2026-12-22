using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Credentials;

/// <summary>Link tokens and short codes, keyed with keys derived from Encryption:Key.</summary>
public class CredentialCrypto(IOptions<EncryptionOptions> options) : ICredentialCrypto
{
    // No 0/O, 1/I/L: a passcode is often read out over the phone.
    private const string PasscodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public string NewNonce()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16));
    }

    public string Token(Guid linkId, string nonce)
    {
        var mac = HMACSHA256.HashData(KeyFor("credential-link"), Encoding.UTF8.GetBytes($"{linkId:N}.{nonce}"));
        return Base64Url.EncodeToString(mac.AsSpan(0, 16));
    }

    public string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public string HashCode(Guid linkId, string code)
    {
        return Convert.ToHexString(HMACSHA256.HashData(KeyFor("credential-code"), Encoding.UTF8.GetBytes($"{linkId:N}.{code}")));
    }

    public string NewPasscode()
    {
        var chars = Enumerable.Range(0, 8).Select(_ => PasscodeAlphabet[RandomNumberGenerator.GetInt32(PasscodeAlphabet.Length)]).ToArray();
        return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
    }

    public string NewOneTimeCode()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    public string NewSessionToken()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    }

    private byte[] KeyFor(string purpose)
    {
        var master = Encoding.UTF8.GetBytes(options.Value.Key);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, info: Encoding.UTF8.GetBytes(purpose));
    }
}
