using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Services;

/// <summary>Output layout: nonce (12 bytes), tag (16 bytes), encrypted data. Strings are Base64Url.</summary>
public class AesSecretCipher(IOptions<EncryptionOptions> options) : ISecretCipher
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string Encrypt(string plainText, string purpose)
    {
        return Base64Url.EncodeToString(Encrypt(Encoding.UTF8.GetBytes(plainText), purpose));
    }

    public string Decrypt(string cipherText, string purpose)
    {
        byte[] data;
        try
        {
            data = Base64Url.DecodeFromChars(cipherText);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("The value is not encrypted data.", ex);
        }

        return Encoding.UTF8.GetString(Decrypt(data, purpose));
    }

    public byte[] Encrypt(byte[] data, string purpose)
    {
        var output = new byte[NonceSize + TagSize + data.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(KeyFor(purpose), TagSize);
        aes.Encrypt(nonce, data, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize));
        return output;
    }

    public byte[] Decrypt(byte[] data, string purpose)
    {
        if (data.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("The value is not encrypted data.");
        }

        var plain = new byte[data.Length - NonceSize - TagSize];
        using var aes = new AesGcm(KeyFor(purpose), TagSize);
        aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);
        return plain;
    }

    private byte[] KeyFor(string purpose)
    {
        var master = Encoding.UTF8.GetBytes(options.Value.Key);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, info: Encoding.UTF8.GetBytes(purpose));
    }
}
