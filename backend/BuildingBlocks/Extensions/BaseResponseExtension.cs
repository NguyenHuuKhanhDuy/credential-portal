using BuildingBlocks.Contexts;
using BuildingBlocks.Models;
using BuildingBlocks.Validation;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Extensions;

public static class BaseResponseExtension
{
    public static ObjectResult BuildObjectResult<T>(this BaseResponse<T> r)
    {
        return Build(r, Fill(new ApiEnvelope<T> { Data = r.Data }, r));
    }

    public static ObjectResult BuildObjectResult<T>(this BasePagingResponse<T> r)
    {
        return Build(r, Fill(new ApiPagedEnvelope<T> { Data = r.Data, Paging = r.Paging }, r));
    }

    public static ObjectResult BuildObjectResult(this BaseResponse r)
    {
        return Build(r, Fill(new ApiEnvelope(), r));
    }

    public static ApiEnvelope ErrorEnvelope(string? message, string? code, List<ValidationError>? errors = null)
    {
        return new() { Success = false, ErrorMessage = message, ErrorMessageCode = code, Errors = errors, TraceId = TraceContext.TraceId };
    }

    private static T Fill<T>(T env, BaseResponse r) where T : ApiEnvelope
    {
        env.Success = r.Success;
        env.ErrorMessage = r.ErrorMessage;
        env.ErrorMessageCode = r.ErrorMessageCode;
        env.Errors = r.Errors;
        env.TraceId = r.Success ? null : TraceContext.TraceId;
        return env;
    }

    private static ObjectResult Build(BaseResponse r, object body)
    {
        return new(body) { StatusCode = (int)r.StatusCode };
    }
}
