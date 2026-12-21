using ShopLite.Domain.Orders;

namespace ShopLite.Application.Orders;

// The Application layer owns this interface; Infrastructure implements it (EF Core on Day 4).
public interface IOrderRepository
{
    // Only STAGES the order (EF Core: adds it to the DbContext). It does not save.
    // The handler calls IUnitOfWork.SaveChangesAsync, which writes the order and the stock changes together.
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
