namespace ShopLite.Domain.Products;

// A normal constructor (not a primary one), so there are no lowercase parameters left in scope
// that could be mixed up with the properties (stock vs Stock) after the object is built.
public sealed class Product
{
    public Product(string name, decimal price, int stock)
    {
        if (price <= 0) throw new DomainException("Price must be greater than 0.");
        if (stock < 0) throw new DomainException("Stock must be greater than or equal to 0.");

        Name = name;
        Price = price;
        Stock = stock;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }

    public void RemoveStock(int quantity)
    {
        EnsurePositive(quantity);

        if (Stock < quantity) throw new DomainException("Stock must be greater than or equal to quantity.");

        Stock -= quantity;
    }

    public void AddStock(int quantity)
    {
        EnsurePositive(quantity);

        Stock += quantity;
    }

    // A question, not a change: lets a caller check every product first and change stock afterwards.
    public bool HasStock(int quantity) => Stock >= quantity;

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be greater than 0.");
    }
}
