namespace BuildingBlocks.Models;

/// <summary>Paging input shared by list queries. Out-of-range values are normalized when they are set.</summary>
public record PagingRequest
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;

    private int _page = 1;
    private int _limit = DefaultLimit;

    public int Page
    {
        get { return _page; }
        init { _page = Math.Max(1, value); }
    }

    public int Limit
    {
        get { return _limit; }
        init { _limit = Math.Clamp(value, 1, MaxLimit); }
    }
}

/// <summary>Paging part of a list response.</summary>
public class PagingDto
{
    public int Page { get; set; }
    public int Limit { get; set; }
    public long TotalItem { get; set; }
    public int TotalPage { get; set; }
}

/// <summary>One page of data together with its paging info.</summary>
public class PagingDataDto<T> where T : class
{
    public PagingDto Paging { get; set; } = new();
    public List<T> Data { get; set; } = [];
}
