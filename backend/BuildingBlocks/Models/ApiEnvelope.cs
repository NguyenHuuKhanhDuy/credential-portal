using BuildingBlocks.Validation;

namespace BuildingBlocks.Models;

public class ApiEnvelope
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorMessageCode { get; set; }
    public List<ValidationError>? Errors { get; set; }
    /// <summary>Incident code shown to users; only set on errors.</summary>
    public string? TraceId { get; set; }
}

public class ApiEnvelope<T> : ApiEnvelope
{
    public T? Data { get; set; }
}

public class ApiPagedEnvelope<T> : ApiEnvelope<List<T>>
{
    public PagingDto? Paging { get; set; }
}
