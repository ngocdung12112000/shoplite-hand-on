namespace ShopLite.Application.Orders;

public sealed record PlaceOrderItem(Guid ProductId, int Quantity);

public sealed record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<PlaceOrderItem> Items);
