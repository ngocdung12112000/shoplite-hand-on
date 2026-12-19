namespace ShopLite.Domain.Orders;

public sealed class OrderLine
{
    public OrderLine(Guid productId, int quantity, decimal unitPrice)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be greater than 0.");

        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Guid ProductId { get; }
    public int Quantity { get; }

    // The price at the moment of ordering. Later changes to the product's price must not change old orders.
    public decimal UnitPrice { get; }

    public decimal LineTotal => Quantity * UnitPrice;
}
