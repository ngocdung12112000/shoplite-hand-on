using NSubstitute;
using ShopLite.Application;
using ShopLite.Application.Caching;
using ShopLite.Application.Orders;
using ShopLite.Application.Products;
using ShopLite.Domain;
using ShopLite.Domain.Orders;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Application;

public class CancelOrderHandlerTests
{
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    private readonly Product _keyboard = new("Keyboard", 60m, 7); // 10 minus the 3 on the order

    private CancelOrderHandler Handler =>
        new(_orders, new FakeProductRepository(_keyboard), _unitOfWork, _cache);

    private Order StoredOrder()
    {
        var order = new Order(Guid.NewGuid(), [new OrderLine(_keyboard.Id, 3, 60m)]);
        order.Place(Substitute.For<IDiscountPolicy>());
        _orders.GetForUpdateAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        return order;
    }

    [Fact]
    public async Task Handle_CancelsTheOrderAndPutsTheStockBack()
    {
        var order = StoredOrder();

        var cancelled = await Handler.HandleAsync(order.Id);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(10, _keyboard.Stock);
    }

    [Fact]
    public async Task Handle_SavesOnceThenRemovesStaleCacheEntries()
    {
        var order = StoredOrder();

        await Handler.HandleAsync(order.Id);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        Received.InOrder(() =>
        {
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _cache.RemoveAsync(ProductCacheKeys.ById(_keyboard.Id), CancellationToken.None);
            _cache.RemoveAsync(ProductCacheKeys.All, CancellationToken.None);
        });
    }

    [Fact]
    public async Task Handle_WhenTheOrderDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Handler.HandleAsync(Guid.NewGuid()));
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenAlreadyCancelled_ThrowsAndChangesNothing()
    {
        var order = StoredOrder();
        order.Cancel();

        await Assert.ThrowsAsync<DomainException>(() => Handler.HandleAsync(order.Id));

        Assert.Equal(7, _keyboard.Stock);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await _cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }
}
