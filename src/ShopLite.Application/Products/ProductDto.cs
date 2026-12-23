using ShopLite.Domain.Products;

namespace ShopLite.Application.Products;

// What a read returns, and what goes into the cache. A plain record survives the trip through JSON;
// the Product entity would not (read-only Id, rules in its constructor).
public sealed record ProductDto(Guid Id, string Name, decimal Price, int Stock)
{
    public static ProductDto From(Product product) => new(product.Id, product.Name, product.Price, product.Stock);
}
