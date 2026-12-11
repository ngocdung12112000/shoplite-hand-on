using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.Api.Endpoints;

// Records: immutable DTOs with value equality, ideal for request/response bodies.
public sealed record CreateProductRequest(string Name, decimal Price, int Stock);

public sealed record ProductResponse(Guid Id, string Name, decimal Price, int Stock)
{
    public static ProductResponse From(Product p) => new(p.Id, p.Name, p.Price, p.Stock);
}

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/products").WithTags("Products");

        group.MapGet("/", ListProducts).WithName("ListProducts").WithOpenApi();
        group.MapGet("/{id:guid}", GetProduct).WithName("GetProduct").WithOpenApi();
        group.MapPost("/", CreateProduct).WithName("CreateProduct").WithOpenApi();

        return app;
    }

    // Parameters are bound automatically: services from DI, CancellationToken
    // from the request (it is cancelled if the client disconnects).
    private static async Task<Ok<List<ProductResponse>>> ListProducts(
        IProductRepository repository, CancellationToken ct)
    {
        var products = await repository.ListAsync(ct);
        return TypedResults.Ok(products.Select(ProductResponse.From).ToList());
    }

    private static async Task<Results<Ok<ProductResponse>, NotFound>> GetProduct(
        Guid id, IProductRepository repository, CancellationToken ct)
    {
        // Pattern matching: "is { } product" means "is not null, and name it product".
        return await repository.GetAsync(id, ct) is { } product
            ? TypedResults.Ok(ProductResponse.From(product))
            : TypedResults.NotFound();
    }

    // Validation (empty name, price <= 0, ...) is Day 2.
    private static async Task<CreatedAtRoute<ProductResponse>> CreateProduct(
        CreateProductRequest request, IProductRepository repository, CancellationToken ct)
    {
        var product = new Product(request.Name, request.Price, request.Stock);
        await repository.AddAsync(product, ct);

        return TypedResults.CreatedAtRoute(
            ProductResponse.From(product), "GetProduct", new { id = product.Id });
    }
}
