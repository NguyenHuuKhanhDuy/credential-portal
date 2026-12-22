using FluentValidation;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Extensions;

/// <summary>Convention: the rule's ErrorMessage is the error code (ErrorCode name) so the localizer can translate it.</summary>
public static class ValidatorExtensions
{
    public static IRuleBuilderOptions<T, string> RequiredField<T>(this IRuleBuilder<T, string> rb)
    {
        return rb.NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
    }

    public static IRuleBuilderOptions<T, string> EmailField<T>(this IRuleBuilder<T, string> rb)
    {
        return rb.NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString())
              .MaximumLength(254).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString())
              .EmailAddress().WithMessage(ErrorCode.FIELD_EMAIL_INVALID.ToString());
    }

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rb)
    {
        return rb.NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString())
              .MinimumLength(8).WithMessage(ErrorCode.FIELD_PASSWORD_WEAK.ToString())
              .Matches("[A-Z]").WithMessage(ErrorCode.FIELD_PASSWORD_WEAK.ToString())
              .Matches("[a-z]").WithMessage(ErrorCode.FIELD_PASSWORD_WEAK.ToString())
              .Matches("[0-9]").WithMessage(ErrorCode.FIELD_PASSWORD_WEAK.ToString());
    }
}
