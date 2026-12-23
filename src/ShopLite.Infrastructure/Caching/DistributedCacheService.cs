using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using ShopLite.Application.Caching;

namespace ShopLite.Infrastructure.Caching;

public sealed class DistributedCacheService : ICacheService
{
    public DistributedCacheService(IDistributedCache cache, ILogger<DistributedCacheService> logger) { }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class =>
        throw new NotImplementedException();

    public Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken = default) where T : class =>
        throw new NotImplementedException();

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
