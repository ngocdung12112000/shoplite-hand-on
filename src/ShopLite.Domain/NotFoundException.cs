namespace ShopLite.Domain;

/// <summary>
/// A requested resource does not exist. The API maps it to HTTP 404.
/// Usage: throw new NotFoundException(nameof(Product), id);
/// </summary>
public sealed class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} '{key}' was not found.")
{
    public string ResourceName { get; } = resourceName;
    public object Key { get; } = key;
}
