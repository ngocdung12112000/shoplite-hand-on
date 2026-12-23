using ShopLite.Application.Caching;
using ShopLite.Domain.Products;

namespace ShopLite.Application.Products;

public sealed class CreateProductHandler
{
    public CreateProductHandler(IProductRepository products, IUnitOfWork unitOfWork, ICacheService cache) { }

    public Task<Product> HandleAsync(string name, decimal price, int stock, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
