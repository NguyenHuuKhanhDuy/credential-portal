using Microsoft.AspNetCore.Authorization;

namespace Portal.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string code) : AuthorizeAttribute($"{PermissionPolicy.Prefix}{code}")
{
    public string Code { get; } = code;
}

public static class PermissionPolicy
{
    public const string Prefix = "perm:";
}
