using Microsoft.EntityFrameworkCore;
using ShopLite.Domain;
using ShopLite.Infrastructure;
using ShopLite.Infrastructure.Persistence;

namespace ShopLite.UnitTests.Infrastructure;

public class EfUnitOfWorkTests
{
    // A DbContext whose SaveChangesAsync fails the way EF does when a rowversion no longer matches:
    // another request changed the row first, so the UPDATE ... WHERE RowVersion = @old touched 0 rows.
    private sealed class LostRaceContext() : ShopDbContext(
        new DbContextOptionsBuilder<ShopDbContext>().UseSqlServer("Server=unused;Database=unused").Options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new DbUpdateConcurrencyException("0 rows affected");
    }

    [Fact]
    public async Task SaveChanges_WhenAnotherRequestChangedTheRowFirst_ThrowsConcurrencyException()
    {
        // Arrange
        await using var context = new LostRaceContext();
        var unitOfWork = new EfUnitOfWork(context);

        // Act + Assert (the API turns ConcurrencyException into HTTP 409)
        await Assert.ThrowsAsync<ConcurrencyException>(() => unitOfWork.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_KeepsTheOriginalErrorAsInnerException()
    {
        // The inner exception stays available for the logs.
        await using var context = new LostRaceContext();

        var thrown = await Assert.ThrowsAsync<ConcurrencyException>(() => new EfUnitOfWork(context).SaveChangesAsync());

        Assert.IsType<DbUpdateConcurrencyException>(thrown.InnerException);
    }
}
