using System.Net;
using BuildingBlocks.Contexts;
using BuildingBlocks.Helpers;
using BuildingBlocks.Localization;
using BuildingBlocks.Validation;

namespace BuildingBlocks.Models;

/// <summary>Standard handler result. Business errors are returned as a response (BadRequest/NotFound/...), not thrown.</summary>
public class BaseResponse
{
    public HttpStatusCode StatusCode { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorMessageCode { get; set; }
    public List<ValidationError>? Errors { get; set; }

    public BaseResponse()
    {
        Success = false;
        StatusCode = HttpStatusCode.InternalServerError;
    }

    public virtual BaseResponse Ok()
    {
        Success = true;
        StatusCode = HttpStatusCode.OK;
        ErrorMessage = null;
        ErrorMessageCode = null;
        Errors = null;
        return this;
    }

    public BaseResponse InternalServerError(Enum errorCode)
    {
        return Fail(HttpStatusCode.InternalServerError, errorCode);
    }
    public BaseResponse NotFound(Enum? code = null)
    {
        return Fail(HttpStatusCode.NotFound, code);
    }
    public BaseResponse BadRequest(Enum? code = null)
    {
        return Fail(HttpStatusCode.BadRequest, code);
    }
    public BaseResponse Unauthorized(Enum? code = null)
    {
        return Fail(HttpStatusCode.Unauthorized, code);
    }
    public BaseResponse Forbidden(Enum? code = null)
    {
        return Fail(HttpStatusCode.Forbidden, code);
    }
    public BaseResponse Conflict(Enum? code = null)
    {
        return Fail(HttpStatusCode.Conflict, code);
    }
    public BaseResponse Locked(Enum? code = null)
    {
        return Fail(HttpStatusCode.Locked, code);
    }
    public BaseResponse ServiceUnavailable(Enum? code = null)
    {
        return Fail(HttpStatusCode.ServiceUnavailable, code);
    }

    public BaseResponse TooManyRequest(string? message = null, Enum? code = null)
    {
        Fail(HttpStatusCode.TooManyRequests, code);
        if (!string.IsNullOrEmpty(message))
        {
            ErrorMessage = message;
        }
        return this;
    }

    public BaseResponse WithValidationErrors(List<ValidationError> errors)
    {
        Errors = errors;
        return this;
    }

    public BaseResponse WithMessage(Enum status)
    {
        ErrorMessage = status.Localize();
        ErrorMessageCode = status.Code();
        return this;
    }

    public BaseResponse WithMessage(Enum status, params object[] args)
    {
        ErrorMessage = string.Format(status.Localize(), args);
        ErrorMessageCode = status.Code();
        return this;
    }

    public BaseResponse WithMessage(string? message = null, string? code = null)
    {
        ErrorMessage = message;
        ErrorMessageCode = code;
        return this;
    }

    public BaseResponse WithSuccess(bool success)
    {
        Success = success;
        return this;
    }

    public BaseResponse WithStatus(HttpStatusCode statusCode)
    {
        StatusCode = statusCode;
        return this;
    }

    private BaseResponse Fail(HttpStatusCode status, Enum? code)
    {
        Success = false;
        StatusCode = status;
        if (code != null)
        {
            WithMessage(code);
        }
        return this;
    }

    public static string? CurrentTraceId => TraceContext.TraceId;

    public override string ToString()
    {
        return JsonHelper.Serialize(this);
    }
}

public class BaseResponse<T> : BaseResponse
{
    public T? Data { get; set; }

    public BaseResponse<T> WithData(T? data)
    {
        Data = data;
        return this;
    }

    public BaseResponse<T> Ok(T? data)
    {
        Ok();
        WithData(data);
        return this;
    }
}

public class BasePagingResponse<T> : BaseResponse<List<T>>
{
    public PagingDto? Paging { get; set; }

    public BasePagingResponse<T> WithPaging(PagingDto paging)
    {
        Paging = paging;
        return this;
    }
}
