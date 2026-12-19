using ShopLite.Domain;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Domain;

public class ProductTests
{
    // Business rule 1: a product's price must be above 0.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WhenPriceIsZeroOrNegative_Throws(decimal price)
    {
        // Arrange
        var create = () => new Product("Keyboard", price, 10);

        // Act + Assert
        Assert.Throws<DomainException>(create);
    }

    // Business rule 1: a product's stock is 0 or more.
    [Fact]
    public void Create_WhenStockIsNegative_Throws()
    {
        // Arrange
        var create = () => new Product("Keyboard", 49.90m, -1);

        // Act + Assert
        Assert.Throws<DomainException>(create);
    }

    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        // Act
        var product = new Product("Keyboard", 49.90m, 10);

        // Assert
        Assert.Equal("Keyboard", product.Name);
        Assert.Equal(49.90m, product.Price);
        Assert.Equal(10, product.Stock);
    }

    [Fact]
    public void RemoveStock_ReducesStock()
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act
        product.RemoveStock(3);

        // Assert
        Assert.Equal(7, product.Stock);
    }

    [Fact]
    public void RemoveStock_WhenQuantityAboveRemainingStock_Throws()
    {
        // Arrange: 10 in stock, 6 removed, so 4 remain
        var product = new Product("Keyboard", 49.90m, 10);
        product.RemoveStock(6);

        // Act + Assert: asking for 6 more must fail, only 4 are left
        Assert.Throws<DomainException>(() => product.RemoveStock(6));
    }

    // Boundary: removing exactly what is in stock is allowed and leaves 0.
    [Fact]
    public void RemoveStock_WhenQuantityEqualsStock_LeavesZero()
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act
        product.RemoveStock(10);

        // Assert
        Assert.Equal(0, product.Stock);
    }

    // Lets a caller check first and change later (PlaceOrderHandler checks every product before touching any).
    [Theory]
    [InlineData(1, true)]
    [InlineData(10, true)]   // exactly the stock: allowed
    [InlineData(11, false)]
    public void HasStock_ComparesQuantityWithCurrentStock(int quantity, bool expected)
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act + Assert
        Assert.Equal(expected, product.HasStock(quantity));
    }

    [Fact]
    public void AddStock_IncreasesStock()
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act
        product.AddStock(5);

        // Assert
        Assert.Equal(15, product.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddStock_WhenQuantityIsZeroOrNegative_Throws(int quantity)
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act + Assert
        Assert.Throws<DomainException>(() => product.AddStock(quantity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RemoveStock_WhenQuantityIsZeroOrNegative_Throws(int quantity)
    {
        // Arrange
        var product = new Product("Keyboard", 49.90m, 10);

        // Act + Assert
        Assert.Throws<DomainException>(() => product.RemoveStock(quantity));
    }
}
