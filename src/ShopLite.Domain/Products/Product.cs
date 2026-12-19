namespace ShopLite.Domain.Products;

// C# 12 primary constructor: the parameters are in scope for the whole class body.
// Business rules (price > 0, stock >= 0, RemoveStock) come on Day 3, test-first.
public sealed class Product(string name, decimal price, int stock)
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; } = name;
    public decimal Price { get; private set; } =
        price > 0 ? price : throw new DomainException("Price must be greater than 0.");
    public int Stock { get; private set; } = stock >= 0 ? stock : throw new DomainException("Stock must be greater than or equal to 0.");

    // Red stub: compiles, does nothing yet. The test asks for the behaviour.
    public void RemoveStock(int quantity)
    {
        if(quantity < 0) throw new DomainException("Quantity must be greater than or equal to 0.");

        if(Stock < quantity) throw new DomainException("Stock must be greater than or equal to quantity.");

        Stock -= quantity;
    }
}
