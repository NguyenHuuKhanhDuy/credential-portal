using System.Text.RegularExpressions;
using FluentValidation;
using Portal.Application.Common.Extensions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments;

public static class DepartmentRules
{
    public const int MaxDepth = 3;

    private static readonly Regex CodePattern = new("^[A-Za-z0-9]+(-[A-Za-z0-9]+)*$", RegexOptions.Compiled);

    public static string NormalizeCode(string code)
    {
        return code.Trim().ToUpperInvariant();
    }

    public static string BuildPath(string? parentPath, string code)
    {
        var prefix = string.IsNullOrEmpty(parentPath) ? "/" : parentPath;
        return prefix + code.ToLowerInvariant() + "/";
    }

    /// <summary>Number of levels of a path: /kd/ is 1, /kd/kd-mn/ is 2.</summary>
    public static int Depth(string path)
    {
        return path.Count(c => c == '/') - 1;
    }

    public static IRuleBuilderOptions<T, string> CodeField<T>(this IRuleBuilder<T, string> rb)
    {
        return rb.RequiredField()
            .MaximumLength(20).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString())
            .Must(c => CodePattern.IsMatch(c.Trim())).WithMessage(ErrorCode.FIELD_INVALID.ToString());
    }
}
