using Microsoft.AspNetCore.Identity;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Settings;
using Portal.Domain.Entities;

namespace Portal.Infrastructure.Services;

/// <summary>Applies the password length and character rules chosen in the security settings.</summary>
public class SettingsPasswordValidator(ISettingsService settings) : IPasswordValidator<AppUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
    {
        var policy = await settings.GetAsync<SecuritySettings>(SettingsKeys.Security);
        var errors = new List<IdentityError>();
        if (string.IsNullOrEmpty(password) || password.Length < policy.PasswordMinLength)
        {
            errors.Add(new IdentityError { Code = "PasswordTooShort", Description = "Password is too short." });
        }
        if (policy.RequireMixedCase && !string.IsNullOrEmpty(password) && (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit)))
        {
            errors.Add(new IdentityError { Code = "PasswordRequiresMixed", Description = "Password needs upper case, lower case and a digit." });
        }
        return errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray());
    }
}
