using BuildingBlocks.Models;
using Microsoft.EntityFrameworkCore;

namespace Portal.Application.Common.Extensions;

public static class QueryablePagingExtensions
{
    /// <summary>Counts the query, then reads one page. The caller applies ordering before calling this.</summary>
    public static async Task<PagingDataDto<T>> ToListAsPageAsync<T>(this IQueryable<T> query, int page, int limit, CancellationToken cancelToken) where T : class
    {
        var result = new PagingDataDto<T>();
        var pagingResponse = new PagingDto
        {
            Limit = limit,
            Page = page
        };
        var totalItem = await query.LongCountAsync(cancelToken);
        if (totalItem == 0)
        {
            result.Paging = pagingResponse;
            return result;
        }

        pagingResponse.TotalItem = totalItem;
        pagingResponse.TotalPage = (int)Math.Ceiling(totalItem / (double)limit);
        var data = await query
            .Skip((page - 1) * limit)
            .Take(limit)
            .AsNoTracking()
            .ToListAsync(cancelToken);

        result.Paging = pagingResponse;
        result.Data = data;
        return result;
    }
}
