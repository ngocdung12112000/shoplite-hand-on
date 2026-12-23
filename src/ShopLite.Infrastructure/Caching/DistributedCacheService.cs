using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using ShopLite.Application.Caching;

namespace ShopLite.Infrastructure.Caching;

// ICacheService over IDistributedCache (Redis in the app), storing values as JSON.
//
// Every catch below is deliberately broad: the database has the real data, so ANY cache problem
// (server down, timeout, unreadable entry) is logged and the request carries on without the cache.
// The exception filter lets a cancelled request stop as usual.
public sealed class DistributedCacheService(IDistributedCache cache, ILogger<DistributedCacheService> logger)
    : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var json = await cache.GetStringAsync(key, cancellationToken);
            return json is null ? null : JsonSerializer.Deserialize<T>(json);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Cache read failed for {CacheKey}", key);
            return null; // same as a miss
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken = default)
        where T : class
    {
        try
        {
            // Every entry expires, so even a missed invalidation cannot stay wrong for ever.
            var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = timeToLive };
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value), options, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Cache write failed for {CacheKey}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // More serious than a failed read: the old value stays until its time to live ends.
            logger.LogWarning(exception, "Cache removal failed for {CacheKey}; it may be stale until it expires", key);
        }
    }
}
