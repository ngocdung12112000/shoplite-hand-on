namespace ShopLite.Application.Caching;

// What the Application layer needs from a cache, with no mention of Redis.
// A cache is only a shortcut: implementations must never throw because the cache is broken.
public interface ICacheService
{
    // Returns null on a miss (nothing cached, expired, or the cache is unreachable).
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
