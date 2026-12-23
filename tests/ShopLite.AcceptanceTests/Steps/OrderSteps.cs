using System.Net;
using System.Net.Http.Json;
using Reqnroll;
using ShopLite.AcceptanceTests.Support;

namespace ShopLite.AcceptanceTests.Steps;

// Translates the business sentences in the feature files into calls to the API.
// All the HTTP details stay here and in Shop, so the feature files never mention them.
[Binding]
public sealed class OrderSteps(Shop shop)
{
    [Given("the discount is switched on")]
    public void GivenTheDiscountIsSwitchedOn() => shop.DiscountEnabled = true;

    [Given("a {string} costs {decimal} and {int} are in stock")]
    public Task GivenAProduct(string name, decimal price, int stock) => shop.AddProductAsync(name, price, stock);

    [When("a customer orders {int} {string}")]
    public Task WhenACustomerOrders(int quantity, string name) => shop.OrderAsync(name, quantity);

    [Then("the order is accepted")]
    public void ThenTheOrderIsAccepted() => Assert.Equal(HttpStatusCode.Created, shop.LastOrder!.StatusCode);

    [Then("the order is refused because there is not enough stock")]
    public async Task ThenTheOrderIsRefusedForLackOfStock()
    {
        Assert.Equal(HttpStatusCode.BadRequest, shop.LastOrder!.StatusCode);
        var problem = await shop.LastOrder.Content.ReadFromJsonAsync<Problem>();
        Assert.Contains("Not enough stock", problem!.Detail); // refused for THIS reason, not any 400
    }

    [Then("{int} {string} are left in stock")]
    public async Task ThenStockIs(int expected, string name) => Assert.Equal(expected, await shop.StockOfAsync(name));

    [Then("the customer pays {decimal}")]
    public async Task ThenTheCustomerPays(decimal expected)
    {
        var order = await shop.LastOrder!.Content.ReadFromJsonAsync<Order>();
        Assert.Equal(expected, order!.Total);
    }

    private sealed record Problem(string Detail);

    private sealed record Order(decimal Total);
}
