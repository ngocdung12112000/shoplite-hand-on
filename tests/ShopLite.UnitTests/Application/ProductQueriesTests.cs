using NSubstitute;
using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Application;

public class ProductQueriesTests
{
    // A FAKE cache: a dictionary that also remembers each entry's time to live.
    private sealed class FakeCache : ICacheService
    {
        public Dictionary<string, (object Value, TimeSpan TimeToLive)> Entries { get; } = [];

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class =>
            Task.FromResult(Entries.TryGetValue(key, out var entry) ? (T?)entry.Value : null);

        public Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken = default)
            where T : class
        {
            Entries[key] = (value, timeToLive);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            Entries.Remove(key);
            return Task.CompletedTask;
        }
    }

    private readonly IProductRepository _products = Substitute.For<IProductRepository>(); // to count calls
    private readonly FakeCache _cache = new();

    private ProductQueries Queries => new(_products, _cache);

    private Product StoredProduct()
    {
        var product = new Product("Keyboard", 49.90m, 10);
        _products.GetAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        _products.ListAsync(Arg.Any<CancellationToken>()).Returns([product]);
        return product;
    }

    [Fact]
    public async Task Get_OnCacheHit_DoesNotCallTheRepository()
    {
        var cached = new ProductDto(Guid.NewGuid(), "Cached", 1m, 1);
        _cache.Entries[ProductCacheKeys.ById(cached.Id)] = (cached, TimeSpan.FromMinutes(5));

        var result = await Queries.GetAsync(cached.Id);

        Assert.Equal(cached, result);
        await _products.DidNotReceiveWithAnyArgs().GetAsync(default, default);
    }

    [Fact]
    public async Task Get_OnCacheMiss_ReturnsTheProductAndCachesItForFiveMinutes()
    {
        var product = StoredProduct();

        var result = await Queries.GetAsync(product.Id);

        Assert.Equal(ProductDto.From(product), result);
        var entry = _cache.Entries[ProductCacheKeys.ById(product.Id)];
        Assert.Equal(result, entry.Value);
        Assert.Equal(TimeSpan.FromMinutes(5), entry.TimeToLive);
    }

    [Fact]
    public async Task Get_Twice_ReadsTheRepositoryOnlyOnce()
    {
        var product = StoredProduct();

        await Queries.GetAsync(product.Id);
        await Queries.GetAsync(product.Id);

        await _products.Received(1).GetAsync(product.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Get_WhenTheProductDoesNotExist_ReturnsNullAndCachesNothing()
    {
        // Caching "not found" would hide a product created a moment later.
        var result = await Queries.GetAsync(Guid.NewGuid());

        Assert.Null(result);
        Assert.Empty(_cache.Entries);
    }

    [Fact]
    public async Task List_OnCacheHit_DoesNotCallTheRepository()
    {
        var cached = new List<ProductDto> { new(Guid.NewGuid(), "Cached", 1m, 1) };
        _cache.Entries[ProductCacheKeys.All] = (cached, TimeSpan.FromMinutes(1));

        var result = await Queries.ListAsync();

        Assert.Equal(cached, result);
        await _products.DidNotReceiveWithAnyArgs().ListAsync(default);
    }

    [Fact]
    public async Task List_OnCacheMiss_ReturnsProductsAndCachesThemForOneMinute()
    {
        var product = StoredProduct();

        var result = await Queries.ListAsync();

        Assert.Equal([ProductDto.From(product)], result);
        var entry = _cache.Entries[ProductCacheKeys.All];
        Assert.Equal([ProductDto.From(product)], (IEnumerable<ProductDto>)entry.Value);
        Assert.Equal(TimeSpan.FromMinutes(1), entry.TimeToLive);
    }
}
