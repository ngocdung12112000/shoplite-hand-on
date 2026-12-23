using Microsoft.Extensions.Options;
using NSubstitute;
using ShopLite.Application;
using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Application.Discounts;
using ShopLite.Application.Orders;
using ShopLite.Domain;
using ShopLite.Domain.Orders;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Application;

public class PlaceOrderHandlerTests
{
    // A MOCK: we do not care what it stores, only whether the handler called it.
    // xUnit creates a new instance of this class for every test, so each test gets a fresh one.
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    private PlaceOrderHandler CreateHandler(FakeProductRepository products, bool discountEnabled = false) =>
        new(products, _orders, new ThresholdDiscountPolicy(Options.Create(
            new DiscountOptions { Enabled = discountEnabled, Threshold = 100m, Percent = 10m })), _unitOfWork, _cache);

    private static PlaceOrderCommand Order(params (Product Product, int Quantity)[] items) =>
        new(Guid.NewGuid(), [.. items.Select(i => new PlaceOrderItem(i.Product.Id, i.Quantity))]);

    private static Product Keyboard(int stock = 10, decimal price = 60m) => new("Keyboard", price, stock);

    private static Product Mouse(int stock = 10, decimal price = 20m) => new("Mouse", price, stock);

    [Fact]
    public async Task Handle_WhenProductDoesNotExist_ThrowsNotFound()
    {
        // Arrange: the repository is empty
        var handler = CreateHandler(new FakeProductRepository());
        var command = new PlaceOrderCommand(Guid.NewGuid(), [new PlaceOrderItem(Guid.NewGuid(), 1)]);

        // Act + Assert (the API turns NotFoundException into HTTP 404)
        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(command));
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenStockIsTooLow_ThrowsDomainException()
    {
        // Arrange
        var keyboard = Keyboard(stock: 5);
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act + Assert
        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(Order((keyboard, 6))));
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenAnyProductHasTooLittleStock_ChangesNothing()
    {
        // Arrange: the keyboard is fine (2 of 10), the mouse is not (5 of 1)
        var keyboard = Keyboard(stock: 10);
        var mouse = Mouse(stock: 1);
        var handler = CreateHandler(new FakeProductRepository(keyboard, mouse));

        // Act
        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(Order((keyboard, 2), (mouse, 5))));

        // Assert: all or nothing, so the keyboard's stock is untouched and nothing was saved
        Assert.Equal(10, keyboard.Stock);
        Assert.Equal(1, mouse.Stock);
        await _orders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_OnSuccess_SavesOrderOnce()
    {
        // Arrange
        var keyboard = Keyboard();
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act
        await handler.HandleAsync(Order((keyboard, 1)));

        // Assert
        await _orders.Received(1).AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_OnSuccess_SavesChangesOnceAfterAddingTheOrder()
    {
        // Arrange
        var keyboard = Keyboard();
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act
        await handler.HandleAsync(Order((keyboard, 1)));

        // Assert: one commit, and only after the order was staged (otherwise it would not be saved)
        Received.InOrder(() =>
        {
            _orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>());
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
        });
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_OnSuccess_ReturnsPlacedOrderForTheCustomer()
    {
        // Arrange
        var keyboard = Keyboard();
        var handler = CreateHandler(new FakeProductRepository(keyboard));
        var command = Order((keyboard, 1));

        // Act
        var order = await handler.HandleAsync(command);

        // Assert
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(command.CustomerId, order.CustomerId);
    }

    [Fact]
    public async Task Handle_OnSuccess_ReducesProductStock()
    {
        // Arrange
        var keyboard = Keyboard(stock: 10);
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act
        await handler.HandleAsync(Order((keyboard, 3)));

        // Assert
        Assert.Equal(7, keyboard.Stock);
    }

    [Fact]
    public async Task Handle_UsesUnitPriceFromProduct()
    {
        // Arrange
        var keyboard = Keyboard(price: 49.90m);
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act
        var order = await handler.HandleAsync(Order((keyboard, 2)));

        // Assert
        var line = Assert.Single(order.Lines);
        Assert.Equal(keyboard.Id, line.ProductId);
        Assert.Equal(49.90m, line.UnitPrice);
        Assert.Equal(2, line.Quantity);
    }

    [Fact]
    public async Task Handle_WhenSubtotalReachesThreshold_AppliesDiscount()
    {
        // Arrange: 2 x 60 = 120, at or above the threshold of 100, 10% off
        var keyboard = Keyboard(price: 60m);
        var handler = CreateHandler(new FakeProductRepository(keyboard), discountEnabled: true);

        // Act
        var order = await handler.HandleAsync(Order((keyboard, 2)));

        // Assert
        Assert.Equal(12m, order.Discount);
        Assert.Equal(108m, order.Total);
    }

    [Fact]
    public async Task Handle_WhenSubtotalIsBelowThreshold_AppliesNoDiscount()
    {
        // Arrange: 1 x 60 = 60, below 100
        var keyboard = Keyboard(price: 60m);
        var handler = CreateHandler(new FakeProductRepository(keyboard), discountEnabled: true);

        // Act
        var order = await handler.HandleAsync(Order((keyboard, 1)));

        // Assert
        Assert.Equal(0m, order.Discount);
        Assert.Equal(60m, order.Total);
    }

    [Fact]
    public async Task Handle_WhenSameProductListedTwice_ThrowsDomainException()
    {
        // Arrange: two lines of 3 would pass a stock of 5 one by one, but together they need 6
        var keyboard = Keyboard(stock: 5);
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        // Act + Assert
        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(Order((keyboard, 3), (keyboard, 3))));
        Assert.Equal(5, keyboard.Stock);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WithNoItems_ThrowsDomainException()
    {
        // Arrange
        var handler = CreateHandler(new FakeProductRepository());
        var command = new PlaceOrderCommand(Guid.NewGuid(), []);

        // Act + Assert
        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(command));
        await _orders.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_OnSuccess_RemovesStaleCacheEntriesAfterSaving()
    {
        // Arrange
        var keyboard = Keyboard();
        var mouse = Mouse();
        var handler = CreateHandler(new FakeProductRepository(keyboard, mouse));

        // Act
        await handler.HandleAsync(Order((keyboard, 1), (mouse, 1)));

        // Assert: AFTER the commit. Removing first would let a reader cache the old stock again.
        Received.InOrder(() =>
        {
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _cache.RemoveAsync(ProductCacheKeys.ById(keyboard.Id), Arg.Any<CancellationToken>());
            _cache.RemoveAsync(ProductCacheKeys.ById(mouse.Id), Arg.Any<CancellationToken>());
            _cache.RemoveAsync(ProductCacheKeys.All, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenTheClientCancelsAfterTheSave_StillRemovesCacheEntries()
    {
        // The order is already committed, so the removal must not be skipped with the request.
        var keyboard = Keyboard();
        var handler = CreateHandler(new FakeProductRepository(keyboard));
        using var request = new CancellationTokenSource();

        await handler.HandleAsync(Order((keyboard, 1)), request.Token);

        await _cache.Received(1).RemoveAsync(ProductCacheKeys.ById(keyboard.Id), CancellationToken.None);
        await _cache.Received(1).RemoveAsync(ProductCacheKeys.All, CancellationToken.None);
    }

    [Fact]
    public async Task Handle_WhenTheOrderFails_RemovesNothing()
    {
        var keyboard = Keyboard(stock: 1);
        var handler = CreateHandler(new FakeProductRepository(keyboard));

        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(Order((keyboard, 2))));

        await _cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenTheSaveFails_RemovesNothing()
    {
        var keyboard = Keyboard();
        var handler = CreateHandler(new FakeProductRepository(keyboard));
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new ConcurrencyException("lost the race")));

        await Assert.ThrowsAsync<ConcurrencyException>(() => handler.HandleAsync(Order((keyboard, 1))));

        await _cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }
}
