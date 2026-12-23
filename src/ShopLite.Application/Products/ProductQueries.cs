using ShopLite.Application.Caching;

namespace ShopLite.Application.Products;

// The product READS, with cache-aside: look in the cache, and on a miss read the database and
// store the answer. Only for reads: anything that CHANGES a product must load it from the
// repository, to get a tracked entity with the current stock and RowVersion.
public sealed class ProductQueries(IProductRepository products, ICacheService cache)
{
    public static readonly TimeSpan ProductTimeToLive = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ListTimeToLive = TimeSpan.FromMinutes(1);

    public async Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var key = ProductCacheKeys.ById(id);
        if (await cache.GetAsync<ProductDto>(key, cancellationToken) is { } cached)
            return cached;

        // "Not found" is not cached, so a product created a moment later is visible at once.
        if (await products.GetAsync(id, cancellationToken) is not { } product)
            return null;

        var dto = ProductDto.From(product);
        await cache.SetAsync(key, dto, ProductTimeToLive, cancellationToken);
        return dto;
    }

    public async Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (await cache.GetAsync<List<ProductDto>>(ProductCacheKeys.All, cancellationToken) is { } cached)
            return cached;

        List<ProductDto> list = [.. (await products.ListAsync(cancellationToken)).Select(ProductDto.From)];
        await cache.SetAsync(ProductCacheKeys.All, list, ListTimeToLive, cancellationToken);
        return list;
    }
}
