using NSubstitute;
using ShopLite.Domain;
using ShopLite.Domain.Orders;

namespace ShopLite.UnitTests.Domain;

public class OrderTests
{
    // Two lines: 2 x 10.00 + 1 x 5.50 = 25.50
    private static Order NewOrder() => new(
        Guid.NewGuid(),
        [new OrderLine(Guid.NewGuid(), 2, 10.00m), new OrderLine(Guid.NewGuid(), 1, 5.50m)]);

    // A stub: NSubstitute returns 0 for Calculate unless told otherwise.
    private static IDiscountPolicy NoDiscount() => Substitute.For<IDiscountPolicy>();

    // Business rule 2: an order has one or more lines.
    [Fact]
    public void Create_WithNoLines_Throws()
    {
        // Arrange
        var create = () => new Order(Guid.NewGuid(), []);

        // Act + Assert
        Assert.Throws<DomainException>(create);
    }

    [Fact]
    public void Create_StartsAsNew()
    {
        Assert.Equal(OrderStatus.New, NewOrder().Status);
    }

    [Fact]
    public void Subtotal_SumsAllLineTotals()
    {
        Assert.Equal(25.50m, NewOrder().Subtotal);
    }

    [Fact]
    public void Place_SetsStatusToPlaced()
    {
        // Arrange
        var order = NewOrder();

        // Act
        order.Place(NoDiscount());

        // Assert
        Assert.Equal(OrderStatus.Placed, order.Status);
    }

    [Fact]
    public void Place_WhenAlreadyPlaced_Throws()
    {
        // Arrange
        var order = NewOrder();
        order.Place(NoDiscount());

        // Act + Assert: rule 5, an order is placed only once
        Assert.Throws<DomainException>(() => order.Place(NoDiscount()));
    }

    [Fact]
    public void Place_WithNoDiscount_TotalEqualsSubtotal()
    {
        // Arrange
        var order = NewOrder();

        // Act
        order.Place(NoDiscount());

        // Assert
        Assert.Equal(0m, order.Discount);
        Assert.Equal(25.50m, order.Total);
    }

    [Fact]
    public void Place_WithDiscount_ReducesTotal()
    {
        // Arrange: the policy is asked about the subtotal and answers 5.00
        var policy = Substitute.For<IDiscountPolicy>();
        policy.Calculate(25.50m).Returns(5.00m);
        var order = NewOrder();

        // Act
        order.Place(policy);

        // Assert
        Assert.Equal(5.00m, order.Discount);
        Assert.Equal(20.50m, order.Total);
    }

    [Fact]
    public void Cancel_WhenPlaced_SetsStatusToCancelled()
    {
        // Arrange
        var order = NewOrder();
        order.Place(NoDiscount());

        // Act
        order.Cancel();

        // Assert
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_Throws()
    {
        // Arrange
        var order = NewOrder();
        order.Place(NoDiscount());
        order.Cancel();

        // Act + Assert: rule 5, an order can be cancelled once
        Assert.Throws<DomainException>(order.Cancel);
    }

    [Fact]
    public void Cancel_WhenNotPlaced_Throws()
    {
        Assert.Throws<DomainException>(NewOrder().Cancel);
    }
}
