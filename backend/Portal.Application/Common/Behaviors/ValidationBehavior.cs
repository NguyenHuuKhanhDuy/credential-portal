using BuildingBlocks.Models;
using BuildingBlocks.Validation;
using FluentValidation;
using MediatR;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Behaviors;

/// <summary>Runs FluentValidation before the handler. Failures are not thrown: returns BadRequest with per-field errors[].</summary>
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : BaseResponse, new()
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct))))
            .SelectMany(r => r.Errors).Where(f => f != null).ToList();
        if (failures.Count == 0)
        {
            return await next();
        }

        var errors = failures
            .GroupBy(f => (f.PropertyName, f.ErrorCode))
            .Select(g => g.First())
            .Select(f => new ValidationError
            {
                Field = ToCamel(f.PropertyName),
                ErrorMessageCode = f.ErrorMessage,
                ErrorMessage = BuildingBlocks.Localization.LocalizationAccessor.Current?.Localize(f.ErrorMessage) ?? f.ErrorMessage
            }).ToList();

        var response = new TResponse();
        response.BadRequest(ErrorCode.VALIDATION_FAILED).WithValidationErrors(errors);
        return response;
    }

    private static string ToCamel(string path)
    {
        return string.Join('.', path.Split('.').Select(p => p.Length == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]));
    }
}
