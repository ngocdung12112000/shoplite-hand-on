using Microsoft.EntityFrameworkCore;
using ShopLite.Application;
using ShopLite.Domain;

namespace ShopLite.Infrastructure.Persistence;

// One SaveChangesAsync = one SQL transaction: the new order, its lines and every stock change
// either all reach the database or none do. A separate class (not the DbContext itself) gives
// us one place to turn EF's concurrency error into our own ConcurrencyException.
public sealed class EfUnitOfWork(ShopDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // The whole transaction rolled back, so no order row and no stock change was saved.
            throw new ConcurrencyException(
                "The data was changed by another request while this one was running. Nothing was saved. Please retry.",
                exception);
        }
    }
}
