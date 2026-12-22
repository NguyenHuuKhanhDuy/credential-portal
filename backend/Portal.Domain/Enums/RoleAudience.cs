namespace Portal.Domain.Enums;

/// <summary>Where a role can be used. Stored as a string on the role.</summary>
public static class RoleAudience
{
    public const string Both = "both";
    public const string Staff = "staff";

    public static string Normalize(string? value)
    {
        if (string.Equals(value, Staff, StringComparison.OrdinalIgnoreCase))
        {
            return Staff;
        }

        return Both;
    }
}
