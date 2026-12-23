using Microsoft.AspNetCore.Http.HttpResults;
using ShopLite.Application.Orders;
using ShopLite.Domain.Orders;

namespace ShopLite.Api.Endpoints;

public sealed record PlaceOrderItemRequest(Guid ProductId, int Quantity);

public sealed record PlaceOrderRequest(Guid CustomerId, List<PlaceOrderItemRequest> Items)
{
    // The SHAPE of the input only (is anything missing or empty?). Business rules such as
    // "quantity above 0", "enough stock" and "no duplicate product" live in the Domain and the handler.
    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (CustomerId == Guid.Empty)
            errors[nameof(CustomerId)] = ["CustomerId is required."];

        // "items": null (or a null element) gets past the compiler's non-null promise, so check it.
        if (Items is null)
            errors[nameof(Items)] = ["Items is required."];
        else if (Items.Any(item => item is null || item.ProductId == Guid.Empty))
            errors[nameof(Items)] = ["Every item needs a productId."];

        return errors;
    }

    public PlaceOrderCommand ToCommand() =>
        new(CustomerId, [.. Items.Select(item => new PlaceOrderItem(item.ProductId, item.Quantity))]);
}

public sealed record OrderLineResponse(Guid ProductId, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderResponse(
    Guid Id, Guid CustomerId, string Status,
    IReadOnlyList<OrderLineResponse> Lines, decimal Subtotal, decimal Discount, decimal Total)
{
    public static OrderResponse From(Order order) => new(
        order.Id, order.CustomerId, order.Status.ToString(),
        [.. order.Lines.Select(line => new OrderLineResponse(line.ProductId, line.Quantity, line.UnitPrice, line.LineTotal))],
        order.Subtotal, order.Discount, order.Total);
}

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");

        group.MapPost("/", PlaceOrder).WithName("PlaceOrder").WithOpenApi();
        group.MapGet("/{id:guid}", GetOrder).WithName("GetOrder").WithOpenApi();
        group.MapPost("/{id:guid}/cancel", CancelOrder).WithName("CancelOrder").WithOpenApi();

        return app;
    }

    // NotFoundException (unknown product) and DomainException (too little stock, empty order, ...)
    // are not caught here: GlobalExceptionHandler turns them into 404 and 400.
    private static async Task<Results<CreatedAtRoute<OrderResponse>, ValidationProblem>> PlaceOrder(
        PlaceOrderRequest request, PlaceOrderHandler handler, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var order = await handler.HandleAsync(request.ToCommand(), ct);

        loggerFactory.CreateLogger(typeof(OrderEndpoints)).LogInformation(
            "Order {OrderId} placed for customer {CustomerId}, total {Total}",
            order.Id, order.CustomerId, order.Total);

        return TypedResults.CreatedAtRoute(OrderResponse.From(order), "GetOrder", new { id = order.Id });
    }

    // Unknown order -> 404, already cancelled -> 400, lost a race -> 409 (all from GlobalExceptionHandler).
    private static async Task<Ok<OrderResponse>> CancelOrder(
        Guid id, CancelOrderHandler handler, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var order = await handler.HandleAsync(id, ct);

        loggerFactory.CreateLogger(typeof(OrderEndpoints)).LogInformation("Order {OrderId} cancelled", order.Id);
        return TypedResults.Ok(OrderResponse.From(order));
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>> GetOrder(
        Guid id, IOrderRepository orders, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        if (await orders.GetAsync(id, ct) is { } order)
            return TypedResults.Ok(OrderResponse.From(order));

        loggerFactory.CreateLogger(typeof(OrderEndpoints)).LogWarning("Order {OrderId} not found", id);
        return TypedResults.NotFound();
    }
}
