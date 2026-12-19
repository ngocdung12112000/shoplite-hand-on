using ShopLite.Domain.Orders;

namespace ShopLite.Application.Orders;

// The Application layer owns this interface; Infrastructure implements it (EF Core on Day 4).
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
