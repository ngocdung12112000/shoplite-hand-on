namespace ShopLite.Application.Products;

// One place for the keys, so the code that reads and the code that removes cannot drift apart.
public static class ProductCacheKeys
{
    public const string All = "products:all";

    public static string ById(Guid id) => $"product:{id}";
}
