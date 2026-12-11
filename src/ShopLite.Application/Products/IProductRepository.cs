using ShopLite.Domain.Products;

namespace ShopLite.Application.Products;

// The Application layer owns this interface; Infrastructure implements it.
// Today: an in-memory list. Day 4: EF Core + SQL Server, with no change here.
public interface IProductRepository
{
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
}
