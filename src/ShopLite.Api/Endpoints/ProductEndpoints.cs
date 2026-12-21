using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Application;
using ShopLite.Application.Products;
using ShopLite.Domain.Products;

namespace ShopLite.Api.Endpoints;

// Records: immutable DTOs with value equality, ideal for request/response bodies.
public sealed record CreateProductRequest(string Name, decimal Price, int Stock)
{
    public const int MaxNameLength = 100;

    // Returns errors keyed by field name; an empty dictionary means the request is valid.
    // This checks the *shape* of the input (HTTP concern). The business rules (price > 0, stock >= 0)
    // move into the Product entity on Day 3, test-first, so they hold no matter who creates a Product.
    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        // The body can contain "name": null even though the type says non-null, so check for it.
        if (string.IsNullOrWhiteSpace(Name))
            errors[nameof(Name)] = ["Name is required."];
        else if (Name.Length > MaxNameLength)
            errors[nameof(Name)] = [$"Name must be at most {MaxNameLength} characters."];

        if (Price <= 0)
            errors[nameof(Price)] = ["Price must be greater than 0."];

        if (Stock < 0)
            errors[nameof(Stock)] = ["Stock must be 0 or more."];

        return errors;
    }
}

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

    // ILogger<T> needs a non-static type, and this class is static, so the logger comes from the factory.
    // The category (the logger's name) is then the full class name, e.g. ShopLite.Api.Endpoints.ProductEndpoints.
    private static async Task<Results<Ok<ProductResponse>, NotFound>> GetProduct(
        Guid id, IProductRepository repository, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        // Pattern matching: "is { } product" means "is not null, and name it product".
        if (await repository.GetAsync(id, ct) is { } product)
            return TypedResults.Ok(ProductResponse.From(product));

        // Message template: {ProductId} becomes a named field, not just text inside a sentence.
        loggerFactory.CreateLogger(typeof(ProductEndpoints))
            .LogWarning("Product {ProductId} not found", id);
        return TypedResults.NotFound();
    }

    // Two possible results, so the return type is Results<A, B>. Swagger documents both.
    private static async Task<Results<CreatedAtRoute<ProductResponse>, ValidationProblem>> CreateProduct(
        CreateProductRequest request, IProductRepository repository, IUnitOfWork unitOfWork,
        ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors); // 400, application/problem+json

        var product = new Product(request.Name, request.Price, request.Stock);
        await repository.AddAsync(product, ct);   // stages the product
        await unitOfWork.SaveChangesAsync(ct);    // writes it: without this line nothing is saved

        loggerFactory.CreateLogger(typeof(ProductEndpoints))
            .LogInformation("Product {ProductId} created with price {Price}", product.Id, product.Price);

        return TypedResults.CreatedAtRoute(
            ProductResponse.From(product), "GetProduct", new { id = product.Id });
    }
}
