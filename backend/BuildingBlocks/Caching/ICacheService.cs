namespace BuildingBlocks.Caching;

/// <summary>Distributed cache (Redis). Redis failures must not break a request: Get returns null, Set/Remove are skipped and a warning is logged.</summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);
}
