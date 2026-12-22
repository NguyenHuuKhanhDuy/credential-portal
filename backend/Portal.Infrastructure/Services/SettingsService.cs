using Portal.Application.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Services;

/// <summary>Settings groups as JSON rows; reads are cached for a few seconds and the cache is cleared on save.</summary>
public class SettingsService(AppDbContext db, IMemoryCache cache, ICurrentUser current, TimeProvider time) : ISettingsService
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(10);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<T> GetAsync<T>(string key, CancellationToken ct = default) where T : class, new()
    {
        var json = await LoadAsync(key, ct);
        if (json is null)
        {
            return new T();
        }
        return JsonSerializer.Deserialize<T>(json, Json) ?? new T();
    }

    public async Task<T> SaveAsync<T>(string key, T value, CancellationToken ct = default, int? expectedVersion = null) where T : class, new()
    {
        var row = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (expectedVersion is { } version && version != (row?.Version ?? 0))
        {
            throw new DbUpdateConcurrencyException("The settings were changed by someone else.");
        }
        var before = row is null ? new T() : JsonSerializer.Deserialize<T>(row.Value, Json) ?? new T();
        var json = JsonSerializer.Serialize(value, Json);
        if (row is null)
        {
            row = new SystemSetting { Key = key };
            db.SystemSettings.Add(row);
        }
        row.Value = json;
        row.UpdatedAt = time.GetUtcNow().UtcDateTime;
        row.UpdatedBy = current.UserId;
        await db.SaveChangesAsync(ct);
        cache.Remove(CacheKey(key));
        return before;
    }

    public async Task<RecordStamp> GetStampAsync(string key, CancellationToken ct = default)
    {
        var row = await db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct);
        return new RecordStamp(row?.Version ?? 0, row?.VersionedBy, row?.VersionedAt);
    }

    private async Task<string?> LoadAsync(string key, CancellationToken ct)
    {
        if (cache.TryGetValue(CacheKey(key), out string? cached))
        {
            return cached;
        }
        var json = await db.SystemSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync(ct);
        cache.Set(CacheKey(key), json, Ttl);
        return json;
    }

    private static string CacheKey(string key)
    {
        return "settings:" + key;
    }
}
