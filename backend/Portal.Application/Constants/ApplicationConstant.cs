namespace Portal.Application.Constants;

public static class ApplicationConstant
{
    public static class Cache
    {
        public static string Permissions(Guid userId, int permVersion)
        {
            return $"perm:{userId:N}:{permVersion}";
        }
        public static string PermVersion(Guid userId)
        {
            return $"permver:{userId:N}";
        }
        public static readonly TimeSpan PermissionsTtl = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan PermVersionTtl = TimeSpan.FromMinutes(30);
    }

    public static class Roles
    {
        public const string Administrator = "Quản trị viên";
        public const string Employee = "Nhân viên";
    }

    public static class Claims
    {
        public const string PermVersion = "perm_version";
        public const string SessionId = "sid";
        public const string Scope = "scope";
        public const string Purpose = "purpose";
        public const string ScopeStaff = "staff";
        public const string PurposeTwoFactor = "2fa";
    }
}
