namespace Portal.Application.Common.Interfaces;

/// <summary>
/// Encrypts and decrypts with the key from Encryption:Key (AES-256-GCM, so altered data is rejected).
/// The purpose separates uses: a value encrypted for one purpose cannot be decrypted for another.
/// </summary>
public interface ISecretCipher
{
    string Encrypt(string plainText, string purpose);

    /// <summary>Throws CryptographicException when the value was altered, or was made with another key or purpose.</summary>
    string Decrypt(string cipherText, string purpose);

    byte[] Encrypt(byte[] data, string purpose);

    byte[] Decrypt(byte[] data, string purpose);
}
