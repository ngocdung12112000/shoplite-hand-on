using ShopLite.Application.Caching;
using ShopLite.Domain.Products;

namespace ShopLite.Application.Products;

public sealed class CreateProductHandler(IProductRepository products, IUnitOfWork unitOfWork, ICacheService cache)
{
    public async Task<Product> HandleAsync(string name, decimal price, int stock, CancellationToken cancellationToken = default)
    {
        var product = new Product(name, price, stock); // throws if a business rule is broken

        await products.AddAsync(product, cancellationToken);   // stages the product
        await unitOfWork.SaveChangesAsync(cancellationToken);  // writes it

        // The cached list no longer contains every product. Removed after the commit, and not cancellable.
        await cache.RemoveAsync(ProductCacheKeys.All, CancellationToken.None);

        return product;
    }
}
