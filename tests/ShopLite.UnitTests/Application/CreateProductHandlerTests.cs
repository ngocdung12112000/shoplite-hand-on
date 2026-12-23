using NSubstitute;
using ShopLite.Application;
using ShopLite.Application.Caching;
using ShopLite.Application.Products;
using ShopLite.Domain;
using ShopLite.Domain.Products;

namespace ShopLite.UnitTests.Application;

public class CreateProductHandlerTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    private CreateProductHandler Handler => new(_products, _unitOfWork, _cache);

    [Fact]
    public async Task Handle_SavesTheProductThenRemovesTheCachedList()
    {
        var product = await Handler.HandleAsync("Keyboard", 49.90m, 10);

        Assert.Equal("Keyboard", product.Name);
        Received.InOrder(() =>
        {
            _products.AddAsync(product, Arg.Any<CancellationToken>());
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _cache.RemoveAsync(ProductCacheKeys.All, CancellationToken.None);
        });
    }

    [Fact]
    public async Task Handle_WhenTheProductIsInvalid_SavesAndRemovesNothing()
    {
        await Assert.ThrowsAsync<DomainException>(() => Handler.HandleAsync("Keyboard", 0m, 10));

        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await _cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }
}
