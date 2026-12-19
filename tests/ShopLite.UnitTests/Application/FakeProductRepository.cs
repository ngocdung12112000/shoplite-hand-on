using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Application;

// A FAKE: a simple working implementation (a dictionary) instead of a database.
// Tests read the products' state afterwards, which is why a fake suits IProductRepository.
internal sealed class FakeProductRepository : IProductRepository
{
    private readonly Dictionary<Guid, Product> _products = [];

    public FakeProductRepository(params Product[] products)
    {
        foreach (var product in products) _products[product.Id] = product;
    }

    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Product>>([.. _products.Values]);

    public Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_products.GetValueOrDefault(id));

    public Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _products[product.Id] = product;
        return Task.CompletedTask;
    }
}
