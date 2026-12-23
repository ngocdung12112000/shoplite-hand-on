using System.Net.Http.Json;

namespace ShopLite.AcceptanceTests.Support;

// What one scenario knows about the shop. Reqnroll creates a new one for every scenario, hands the
// same instance to every step class in it ("context injection"), and disposes it at the end.
public sealed class Shop : IDisposable
{
    private readonly Dictionary<string, Guid> _productIds = [];
    private ShopApiFactory? _factory;
    private HttpClient? _client;
    private Guid _lastOrderId;

    // Must be set before the first request, because the app reads it when it starts.
    public bool DiscountEnabled { get; set; }

    // The answer to the last order.
    public HttpResponseMessage? LastOrder { get; private set; }

    private HttpClient Client
    {
        get
        {
            if (_client is null)
            {
                _factory = new ShopApiFactory { DiscountEnabled = DiscountEnabled };
                _client = _factory.CreateClient();
            }

            return _client;
        }
    }

    public async Task AddProductAsync(string name, decimal price, int stock)
    {
        var response = await Client.PostAsJsonAsync("/products", new { name, price, stock });
        response.EnsureSuccessStatusCode();
        _productIds[name] = (await response.Content.ReadFromJsonAsync<Product>())!.Id;
    }

    public async Task OrderAsync(string productName, int quantity)
    {
        LastOrder = await Client.PostAsJsonAsync("/orders", new
        {
            customerId = Guid.NewGuid(),
            items = new[] { new { productId = _productIds[productName], quantity } },
        });

        // A new order's address is in the Location header; its last part is the id.
        if (LastOrder.Headers.Location is { } location)
            _lastOrderId = Guid.Parse(location.Segments[^1]);
    }

    // The answer to the last cancellation.
    public HttpResponseMessage? LastCancellation { get; private set; }

    public async Task CancelLastOrderAsync()
    {
        LastCancellation = await Client.PostAsync($"/orders/{_lastOrderId}/cancel", null);
    }

    public async Task<int> StockOfAsync(string productName) =>
        (await Client.GetFromJsonAsync<Product>($"/products/{_productIds[productName]}"))!.Stock;

    public void Dispose()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private sealed record Product(Guid Id, int Stock);

}
