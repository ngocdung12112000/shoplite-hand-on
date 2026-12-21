using Microsoft.EntityFrameworkCore;
using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.Infrastructure.Products;

// Scoped: it holds the request's DbContext, so it must live exactly as long as one request.
// A singleton holding a scoped DbContext would keep one context alive for the whole app,
// share it between parallel requests (DbContext is not thread-safe) and cache stale data.
public sealed class EfProductRepository(ShopDbContext context) : IProductRepository
{
    // Read only, so AsNoTracking: EF skips the change-tracking bookkeeping it would never use.
    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default) =>
        await context.Products.AsNoTracking().OrderBy(product => product.Name).ToListAsync(cancellationToken);

    // TRACKED on purpose: the place-order handler changes the stock of what this returns,
    // and EF only writes changes to entities it is tracking.
    public Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    // Stages the product. Nothing reaches the database until IUnitOfWork.SaveChangesAsync.
    public async Task AddAsync(Product product, CancellationToken cancellationToken = default) =>
        await context.Products.AddAsync(product, cancellationToken);
}
