using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ShopLite.Infrastructure;

namespace ShopLite.AcceptanceTests.Support;

// Runs the REAL API in memory (same endpoints, handlers and error handling), with the two things
// that need Docker swapped out: SQL Server -> SQLite in memory, Redis -> in-memory cache.
// One factory = one empty database, so scenarios cannot affect each other.
//
// Limit: SQLite never fills the rowversion column, so nothing here tests concurrency.
public sealed class ShopApiFactory : WebApplicationFactory<Program>
{
    // An in-memory SQLite database lives only as long as its connection, so keep this one open.
    private readonly SqliteConnection _database = new("Data Source=:memory:");

    public bool DiscountEnabled { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _database.Open();

        // Not "Development", so the app does not run SQL Server migrations or read user secrets.
        builder.UseEnvironment("Testing");

        // Program.cs insists on these; neither is ever connected to.
        builder.UseSetting("ConnectionStrings:ShopDb", "Server=unused");
        builder.UseSetting("ConnectionStrings:Redis", "unused:6379");

        builder.UseSetting("Discount:Enabled", DiscountEnabled.ToString());

        // Runs after the app's own registrations, so these replace them.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ShopDbContext>>();
            services.AddDbContext<ShopDbContext>(options => options.UseSqlite(_database));

            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Build the tables straight from the EF model; the migrations are written for SQL Server.
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ShopDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _database.Dispose();
    }
}
