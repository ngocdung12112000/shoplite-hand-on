using ShopLite.Domain;
using ShopLite.Domain.Orders;

namespace ShopLite.UnitTests.Domain;

public class OrderLineTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WhenQuantityIsZeroOrNegative_Throws(int quantity)
    {
        // Arrange
        var create = () => new OrderLine(Guid.NewGuid(), quantity, 10m);

        // Act + Assert
        Assert.Throws<DomainException>(create);
    }

    [Fact]
    public void LineTotal_IsQuantityTimesUnitPrice()
    {
        // Arrange
        var line = new OrderLine(Guid.NewGuid(), 3, 4.50m);

        // Act + Assert
        Assert.Equal(13.50m, line.LineTotal);
    }
}
