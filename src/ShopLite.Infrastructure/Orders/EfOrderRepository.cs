using ShopLite.Application.Orders;
using ShopLite.Domain.Orders;

namespace ShopLite.Infrastructure.Orders;

public sealed class EfOrderRepository(ShopDbContext context) : IOrderRepository
{
    // Stages the order and its lines. IUnitOfWork.SaveChangesAsync writes them.
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        await context.Orders.AddAsync(order, cancellationToken);
}
