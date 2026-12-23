using ShopLite.Application.Caching;

namespace ShopLite.Application.Products;

public sealed class ProductQueries
{
    public static readonly TimeSpan ProductTimeToLive = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ListTimeToLive = TimeSpan.FromMinutes(1);

    public ProductQueries(IProductRepository products, ICacheService cache) { }

    public Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
