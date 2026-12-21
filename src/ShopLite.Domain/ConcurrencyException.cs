namespace ShopLite.Domain;

/// <summary>
/// Someone else changed the same data between our read and our save, so our change was NOT saved.
/// The API maps it to HTTP 409; the client can retry and will see the new state.
/// Lives in the Domain so the API never has to know about EF Core's own exception type.
/// </summary>
public sealed class ConcurrencyException(string message, Exception? innerException = null)
    : Exception(message, innerException);
