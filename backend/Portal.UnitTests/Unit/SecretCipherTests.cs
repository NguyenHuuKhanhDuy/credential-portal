using System.Security.Cryptography;
using Portal.Application.Options;
using Portal.Infrastructure.Services;

namespace Portal.UnitTests.Unit;

public class SecretCipherTests
{
    private static AesSecretCipher Cipher(string key = "unit-test-encryption-key-0123456789abcdef")
    {
        return new AesSecretCipher(Microsoft.Extensions.Options.Options.Create(new EncryptionOptions { Key = key }));
    }

    [Fact]
    public void Decrypt_ReturnsWhatWasEncrypted_AndEveryEncryptionDiffers()
    {
        var first = Cipher().Encrypt("Mật khẩu 123", "test");
        var second = Cipher().Encrypt("Mật khẩu 123", "test");

        Assert.NotEqual(first, second);
        Assert.Equal("Mật khẩu 123", Cipher().Decrypt(first, "test"));
    }

    [Fact]
    public void Decrypt_RefusesAnotherKeyOrPurposeAndAlteredData()
    {
        var value = Cipher().Encrypt("secret", "test");
        var altered = value[..^2] + (value[^2] == 'A' ? 'B' : 'A') + value[^1];

        Assert.ThrowsAny<CryptographicException>(() => Cipher("another-encryption-key-0123456789abcdefgh").Decrypt(value, "test"));
        Assert.ThrowsAny<CryptographicException>(() => Cipher().Decrypt(value, "other"));
        Assert.ThrowsAny<CryptographicException>(() => Cipher().Decrypt(altered, "test"));
        Assert.ThrowsAny<CryptographicException>(() => Cipher().Decrypt("not base64 !", "test"));
    }
}
