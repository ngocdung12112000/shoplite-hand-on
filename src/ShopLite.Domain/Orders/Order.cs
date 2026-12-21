namespace ShopLite.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderLine> _lines;

    // For EF Core only: it calls this when reading an order from the database, then fills the
    // fields and properties. Private, so no other code can create an order without lines.
    private Order() => _lines = [];

    public Order(Guid customerId, IReadOnlyCollection<OrderLine> lines)
    {
        if (lines.Count == 0) throw new DomainException("An order needs at least one line.");

        CustomerId = customerId;
        _lines = [.. lines]; // a copy, so the caller cannot change the order's lines afterwards
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid CustomerId { get; }
    public IReadOnlyList<OrderLine> Lines => _lines;
    public OrderStatus Status { get; private set; } = OrderStatus.New;

    public decimal Subtotal => _lines.Sum(line => line.LineTotal);
    public decimal Discount { get; private set; }
    public decimal Total => Subtotal - Discount;

    public void Place(IDiscountPolicy discountPolicy)
    {
        if (Status != OrderStatus.New) throw new DomainException("Only a new order can be placed.");

        Discount = discountPolicy.Calculate(Subtotal);
        Status = OrderStatus.Placed;
    }

    public void Cancel()
    {
        if (Status != OrderStatus.Placed) throw new DomainException("Only a placed order can be cancelled.");

        Status = OrderStatus.Cancelled;
    }
}
