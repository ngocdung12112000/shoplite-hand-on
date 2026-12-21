using ShopLite.Application;

namespace ShopLite.Infrastructure.Persistence;

// One SaveChangesAsync = one SQL transaction: the new order, its lines and every stock change
// either all reach the database or none do. A separate class (not the DbContext itself) gives
// Step 7 a single place to turn EF's concurrency error into our own ConcurrencyException.
public sealed class EfUnitOfWork(ShopDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await context.SaveChangesAsync(cancellationToken);
}
