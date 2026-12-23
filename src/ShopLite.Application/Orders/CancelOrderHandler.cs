using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Domain;
using ShopLite.Domain.Orders;
using ShopLite.Domain.Products;

namespace ShopLite.Application.Orders;

// Cancelling a placed order returns its quantities to stock, in one SaveChangesAsync (one transaction).
public sealed class CancelOrderHandler(
    IOrderRepository orders, IProductRepository products, IUnitOfWork unitOfWork, ICacheService cache)
{
    public async Task<Order> HandleAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetForUpdateAsync(orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        order.Cancel(); // throws unless the order is Placed, before any stock is touched

        foreach (var line in order.Lines)
        {
            var product = await products.GetAsync(line.ProductId, cancellationToken)
                ?? throw new NotFoundException(nameof(Product), line.ProductId);

            product.AddStock(line.Quantity);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // After the commit, and not cancellable: the stock has changed, so the cached values are old.
        foreach (var line in order.Lines)
            await cache.RemoveAsync(ProductCacheKeys.ById(line.ProductId), CancellationToken.None);
        await cache.RemoveAsync(ProductCacheKeys.All, CancellationToken.None);

        return order;
    }
}
