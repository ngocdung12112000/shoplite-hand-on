using System.Net;
using System.Net.Http.Json;
using ShopLite.AcceptanceTests.Support;

namespace ShopLite.AcceptanceTests;

// Proves the test host itself works, so a failing scenario later means the behaviour is wrong,
// not the plumbing.
public class TestHostSmokeTests
{
    private sealed record Product(Guid Id, string Name, decimal Price, int Stock);

    [Fact]
    public async Task AnOrderGoesThroughTheWholeApi_AndTheStockReadAfterwardsIsNew()
    {
        using var factory = new ShopApiFactory();
        using var client = factory.CreateClient();

        var created = await client.PostAsJsonAsync("/products", new { name = "Keyboard", price = 60m, stock = 5 });
        var product = (await created.Content.ReadFromJsonAsync<Product>())!;
        await client.GetAsync($"/products/{product.Id}"); // fills the cache with stock 5

        var order = await client.PostAsJsonAsync("/orders", new
        {
            customerId = Guid.NewGuid(),
            items = new[] { new { productId = product.Id, quantity = 2 } },
        });

        Assert.Equal(HttpStatusCode.Created, order.StatusCode);
        Assert.Equal(3, (await client.GetFromJsonAsync<Product>($"/products/{product.Id}"))!.Stock);
    }

    [Fact]
    public async Task EachFactoryHasItsOwnEmptyDatabase()
    {
        using var first = new ShopApiFactory();
        using var second = new ShopApiFactory();
        await first.CreateClient().PostAsJsonAsync("/products", new { name = "Mouse", price = 20m, stock = 1 });

        var inSecond = await second.CreateClient().GetFromJsonAsync<List<Product>>("/products");

        Assert.Empty(inSecond!);
    }
}
