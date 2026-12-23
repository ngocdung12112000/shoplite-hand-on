using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ShopLite.Domain.Orders;
using ShopLite.Domain.Products;
using ShopLite.Infrastructure;

namespace ShopLite.UnitTests.Infrastructure;

// These tests only BUILD the EF model; they never connect to a database.
// The connection string is a dummy, and GenerateCreateScript() just prints the SQL EF would run.
public class ShopDbContextMappingTests
{
    private static ShopDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ShopDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options);

    [Theory]
    [InlineData(typeof(Product), nameof(Product.Price))]
    [InlineData(typeof(Order), nameof(Order.Discount))]
    [InlineData(typeof(OrderLine), nameof(OrderLine.UnitPrice))]
    public void Model_StatesMoneyPrecisionExplicitly(Type entity, string property)
    {
        // SQL Server happens to default decimal to (18,2), so the SQL script looks the same either way.
        // Asking the model proves the configuration SAYS it, instead of relying on a default that can change.
        using var context = CreateContext();
        var column = context.Model.FindEntityType(entity)!.FindProperty(property)!;

        Assert.Equal(18, column.GetPrecision());
        Assert.Equal(2, column.GetScale());
    }

    [Fact]
    public void Model_StoresOrderStatusAsText()
    {
        using var context = CreateContext();
        var status = context.Model.FindEntityType(typeof(Order))!.FindProperty(nameof(Order.Status))!;

        Assert.Equal(typeof(string), status.GetProviderClrType() ?? status.ClrType);
    }

    [Fact]
    public void Model_DoesNotStoreComputedValues()
    {
        // Subtotal, Total and LineTotal are calculated from other columns, so storing them could let them disagree.
        using var context = CreateContext();
        var order = context.Model.FindEntityType(typeof(Order))!;
        var line = context.Model.FindEntityType(typeof(OrderLine))!;

        Assert.Null(order.FindProperty(nameof(Order.Subtotal)));
        Assert.Null(order.FindProperty(nameof(Order.Total)));
        Assert.Null(line.FindProperty(nameof(OrderLine.LineTotal)));
    }

    [Fact]
    public void Model_StoresOrderLinesInTheirOwnTable()
    {
        using var context = CreateContext();
        var line = context.Model.FindEntityType(typeof(OrderLine))!;

        Assert.Equal("OrderLines", line.GetTableName());
        Assert.Contains(line.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(Order));
    }

    [Fact]
    public void Model_MapsTheReadOnlyIdOfEveryEntity()
    {
        // Id has no setter, so EF would skip it unless the configuration names it.
        using var context = CreateContext();

        Assert.Equal(nameof(Product.Id), context.Model.FindEntityType(typeof(Product))!.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(nameof(Order.Id), context.Model.FindEntityType(typeof(Order))!.FindPrimaryKey()!.Properties.Single().Name);
    }

    [Fact]
    public void Model_GivesProductARowVersionWithoutAPropertyOnTheClass()
    {
        // A shadow property: the column exists in the table and in EF's change tracking,
        // but the Product class stays free of database details.
        using var context = CreateContext();
        var product = context.Model.FindEntityType(typeof(Product))!;
        var rowVersion = product.FindProperty("RowVersion");

        Assert.NotNull(rowVersion);
        Assert.True(rowVersion.IsShadowProperty());
        Assert.True(rowVersion.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);
        Assert.Null(typeof(Product).GetProperty("RowVersion"));
    }

    [Fact]
    public void Model_UsesOrderStatusAsAConcurrencyToken()
    {
        // EF then updates an order only if its status is still the one that was read, so two
        // parallel cancels cannot both return the stock.
        using var context = CreateContext();
        var status = context.Model.FindEntityType(typeof(Order))!.FindProperty(nameof(Order.Status))!;

        Assert.True(status.IsConcurrencyToken);
    }

    [Fact]
    public void Model_LimitsProductNameLength()
    {
        using var context = CreateContext();
        var name = context.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.Name))!;

        Assert.Equal(100, name.GetMaxLength());
        Assert.False(name.IsNullable);
    }
}
