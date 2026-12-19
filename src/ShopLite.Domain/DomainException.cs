namespace ShopLite.Domain;

/// <summary>
/// A business rule was broken, e.g. a price of 0 or ordering more than the stock.
/// The API maps it to HTTP 400. Not sealed, so specific rules can subclass it later
/// (for example an InsufficientStockException on Day 3).
/// </summary>
public class DomainException(string message) : Exception(message);
