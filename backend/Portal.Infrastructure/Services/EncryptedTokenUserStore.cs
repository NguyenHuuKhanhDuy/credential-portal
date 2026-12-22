using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Services;

/// <summary>
/// Identity keeps the two-factor secret and the recovery codes as user tokens. This store encrypts their values,
/// so a copy of the database alone is not enough to produce sign-in codes.
/// </summary>
public class EncryptedTokenUserStore(AppDbContext context, ISecretCipher cipher, IdentityErrorDescriber describer)
    : UserStore<AppUser, AppRole, AppDbContext, Guid>(context, describer)
{
    private const string Purpose = "identity-user-token";

    public override Task SetTokenAsync(AppUser user, string loginProvider, string name, string? value, CancellationToken cancellationToken)
    {
        var encrypted = value is null ? null : cipher.Encrypt(value, Purpose);
        return base.SetTokenAsync(user, loginProvider, name, encrypted, cancellationToken);
    }

    public override async Task<string?> GetTokenAsync(AppUser user, string loginProvider, string name, CancellationToken cancellationToken)
    {
        var value = await base.GetTokenAsync(user, loginProvider, name, cancellationToken);
        if (value is null)
        {
            return null;
        }

        return cipher.Decrypt(value, Purpose);
    }
}
