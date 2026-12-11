using System.Collections.Concurrent;
using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.Infrastructure.Products;

// Registered as a singleton: one shared store for the app's lifetime.
// ConcurrentDictionary because several requests can hit it at the same time.
public sealed class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<Guid, Product> _products = new();

    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default)
    {
        // C# 12 collection expression: [.. source] copies into the target type.
        IReadOnlyList<Product> products = [.. _products.Values.OrderBy(p => p.Name)];
        return Task.FromResult(products);
    }

    public Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_products.GetValueOrDefault(id));

    public Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _products[product.Id] = product;
        return Task.CompletedTask;
    }
}
