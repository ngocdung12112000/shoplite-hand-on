using Microsoft.EntityFrameworkCore;
using ShopLite.Application.Orders;
using ShopLite.Domain.Orders;

namespace ShopLite.Infrastructure.Orders;

public sealed class EfOrderRepository(ShopDbContext context) : IOrderRepository
{
    // Stages the order and its lines. IUnitOfWork.SaveChangesAsync writes them.
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        await context.Orders.AddAsync(order, cancellationToken);

    // AsNoTracking: this is a read, nothing will be changed afterwards.
    // The lines are an OWNED collection, which EF always loads together with the order
    // (one query with a JOIN), so there is no N+1 and no Include() is needed.
    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Orders.AsNoTracking().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    // TRACKED, unlike GetAsync, because the caller is going to change the order.
    public Task<Order?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Orders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
}
