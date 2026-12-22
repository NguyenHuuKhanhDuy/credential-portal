using Microsoft.AspNetCore.DataProtection;
using Portal.Application.Common.Interfaces;

namespace Portal.Infrastructure.Services;

/// <summary>
/// What ASP.NET Identity uses to protect its password reset tokens. Backed by ISecretCipher, so there is no key ring
/// to store: every instance with the same Encryption:Key reads the others' tokens.
/// </summary>
public class CipherDataProtectionProvider(ISecretCipher cipher) : IDataProtectionProvider
{
    public IDataProtector CreateProtector(string purpose)
    {
        return new Protector(cipher, purpose);
    }

    private sealed class Protector(ISecretCipher cipher, string purpose) : IDataProtector
    {
        public IDataProtector CreateProtector(string subPurpose)
        {
            return new Protector(cipher, $"{purpose}/{subPurpose}");
        }

        public byte[] Protect(byte[] plaintext)
        {
            return cipher.Encrypt(plaintext, purpose);
        }

        public byte[] Unprotect(byte[] protectedData)
        {
            return cipher.Decrypt(protectedData, purpose);
        }
    }
}
