using ShopLite.Domain.Orders;

namespace ShopLite.Application.Orders;

// The Application layer owns this interface; Infrastructure implements it (EF Core on Day 4).
public interface IOrderRepository
{
    // Only STAGES the order (EF Core: adds it to the DbContext). It does not save.
    // The handler calls IUnitOfWork.SaveChangesAsync, which writes the order and the stock changes together.
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    // A read: returns the order WITH its lines, or null when there is no such order.
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    // For a CHANGE: the returned order is tracked, so SaveChangesAsync writes what changes on it.
    Task<Order?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
}
