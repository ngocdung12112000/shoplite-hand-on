namespace ShopLite.Application;

// The repositories only STAGE changes (add an order, change a product's stock).
// The unit of work COMMITS them all at once. With EF Core, one SaveChanges call is
// one database transaction, so either every change is saved or none is.
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
