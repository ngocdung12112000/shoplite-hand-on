using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Domain;
using ShopLite.Domain.Orders;
using ShopLite.Domain.Products;

namespace ShopLite.Application.Orders;

// Business rule 3: placing an order fails if any line asks for more than the stock.
// Otherwise stock goes down by each line's quantity and the order is saved.
// The stock change and the new order are committed together by one SaveChangesAsync call,
// which is one database transaction: everything is saved or nothing is.
public sealed class PlaceOrderHandler(
    IProductRepository products, IOrderRepository orders, IDiscountPolicy discountPolicy, IUnitOfWork unitOfWork,
    ICacheService cache)
{
    public async Task<Order> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        // Two lines for the same product would each pass the stock check alone but not together.
        if (command.Items.Select(item => item.ProductId).Distinct().Count() != command.Items.Count)
            throw new DomainException("A product can appear only once in an order.");

        // Phase 1: load, check and build. Nothing is changed yet, so a failure on the
        // second product cannot leave the first product's stock already reduced.
        var lines = new List<OrderLine>();
        var stockChanges = new List<(Product Product, int Quantity)>();

        foreach (var item in command.Items)
        {
            var product = await products.GetAsync(item.ProductId, cancellationToken)
                ?? throw new NotFoundException(nameof(Product), item.ProductId);

            // The line takes the price at this moment, and rejects a quantity of 0 or less.
            lines.Add(new OrderLine(product.Id, item.Quantity, product.Price));

            if (!product.HasStock(item.Quantity))
                throw new DomainException($"Not enough stock for '{product.Name}'.");

            stockChanges.Add((product, item.Quantity));
        }

        var order = new Order(command.CustomerId, lines); // rejects an order with no lines

        // Phase 2: everything is valid, so change stock, place the order and save it once.
        foreach (var (product, quantity) in stockChanges)
            product.RemoveStock(quantity);

        order.Place(discountPolicy);
        await orders.AddAsync(order, cancellationToken);   // stages the order only
        await unitOfWork.SaveChangesAsync(cancellationToken); // one commit: order + stock changes

        // Invalidate only AFTER the commit: removed earlier, a reader could cache the old stock again.
        // CancellationToken.None, because the order is saved and a client that hangs up now must not
        // leave stale entries behind. (A reader that loaded the old row just before the commit can still
        // store it just after this; the entry's time to live limits how long that lasts.)
        foreach (var (product, _) in stockChanges)
            await cache.RemoveAsync(ProductCacheKeys.ById(product.Id), CancellationToken.None);
        await cache.RemoveAsync(ProductCacheKeys.All, CancellationToken.None);

        return order;
    }
}
