using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Domain.Orders;

namespace ShopLite.Application.Orders;

public sealed class CancelOrderHandler
{
    public CancelOrderHandler(IOrderRepository orders, IProductRepository products, IUnitOfWork unitOfWork, ICacheService cache) { }

    public Task<Order> HandleAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
