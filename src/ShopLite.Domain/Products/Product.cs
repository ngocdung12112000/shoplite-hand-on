namespace ShopLite.Domain.Products;

// C# 12 primary constructor: the parameters are in scope for the whole class body.
// Business rules (price > 0, stock >= 0, RemoveStock) come on Day 3, test-first.
public sealed class Product(string name, decimal price, int stock)
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; } = name;
    public decimal Price { get; private set; } = price;
    public int Stock { get; private set; } = stock;
}
