using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ShopLite.Infrastructure.Caching;

namespace ShopLite.UnitTests.Infrastructure;

public class DistributedCacheServiceTests
{
    private sealed record Item(Guid Id, string Name, decimal Price);

    // A real in-memory IDistributedCache: the same interface Redis implements, without a server.
    private readonly IDistributedCache _memory =
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    private static DistributedCacheService Service(IDistributedCache cache) =>
        new(cache, NullLogger<DistributedCacheService>.Instance);

    // A cache where every call fails, like Redis being down.
    private static IDistributedCache BrokenCache()
    {
        var cache = Substitute.For<IDistributedCache>();
        var down = new InvalidOperationException("Redis is down");
        cache.GetAsync(default!, default).ThrowsAsyncForAnyArgs(down);
        cache.SetAsync(default!, default!, default!, default).ThrowsAsyncForAnyArgs(down);
        cache.RemoveAsync(default!, default).ThrowsAsyncForAnyArgs(down);
        return cache;
    }

    [Fact]
    public async Task Get_AfterSet_ReturnsTheSameValue()
    {
        var service = Service(_memory);
        var item = new Item(Guid.NewGuid(), "Keyboard", 49.90m);

        await service.SetAsync("k", item, TimeSpan.FromMinutes(5));

        Assert.Equal(item, await service.GetAsync<Item>("k"));
    }

    [Fact]
    public async Task Get_WhenNothingIsCached_ReturnsNull()
    {
        Assert.Null(await Service(_memory).GetAsync<Item>("missing"));
    }

    [Fact]
    public async Task Get_AfterRemove_ReturnsNull()
    {
        var service = Service(_memory);
        await service.SetAsync("k", new Item(Guid.NewGuid(), "Mouse", 20m), TimeSpan.FromMinutes(5));

        await service.RemoveAsync("k");

        Assert.Null(await service.GetAsync<Item>("k"));
    }

    [Fact]
    public async Task Set_UsesTheGivenTimeToLive()
    {
        var cache = Substitute.For<IDistributedCache>();

        await Service(cache).SetAsync("k", new Item(Guid.NewGuid(), "Mouse", 20m), TimeSpan.FromMinutes(5));

        await cache.Received(1).SetAsync("k", Arg.Any<byte[]>(),
            Arg.Is<DistributedCacheEntryOptions>(o => o.AbsoluteExpirationRelativeToNow == TimeSpan.FromMinutes(5)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Get_WhenTheStoredTextIsNotValidJson_ReturnsNull()
    {
        // E.g. an old entry written by a previous version of the app.
        await _memory.SetAsync("k", Encoding.UTF8.GetBytes("not json"));

        Assert.Null(await Service(_memory).GetAsync<Item>("k"));
    }

    [Fact]
    public async Task Get_WhenTheCacheIsDown_ReturnsNullInsteadOfThrowing()
    {
        Assert.Null(await Service(BrokenCache()).GetAsync<Item>("k"));
    }

    [Fact]
    public async Task SetAndRemove_WhenTheCacheIsDown_DoNotThrow()
    {
        var service = Service(BrokenCache());

        await service.SetAsync("k", new Item(Guid.NewGuid(), "Mouse", 20m), TimeSpan.FromMinutes(1));
        await service.RemoveAsync("k");
    }

    [Fact]
    public async Task Get_WhenTheCallerCancels_DoesNotSwallowTheCancellation()
    {
        // A cancelled request is not a broken cache: it must stop, not carry on to the database.
        var cache = Substitute.For<IDistributedCache>();
        cache.GetAsync(default!, default).ThrowsAsyncForAnyArgs(new OperationCanceledException());
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Service(cache).GetAsync<Item>("k", cancelled.Token));
    }
}
