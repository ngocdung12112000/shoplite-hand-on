using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Domain.Products;

namespace ShopLite.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        // Id has no setter, so EF does not map it by convention. Naming it here makes EF write it
        // through the backing field. The domain creates the Guid, so the database must not generate one.
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();

        // 100 matches CreateProductRequest.MaxNameLength.
        builder.Property(product => product.Name).IsRequired().HasMaxLength(100);
        builder.Property(product => product.Price).HasPrecision(18, 2);
        builder.Property(product => product.Stock);

        // A rowversion: SQL Server changes this 8-byte value on every UPDATE of the row. EF adds
        // "AND RowVersion = @valueWeRead" to each UPDATE, so if another request changed the row first,
        // 0 rows match and EF throws instead of silently overwriting (a "lost update", e.g. stock -1).
        // A shadow property: it lives in the table and in EF, not in the Product class.
        builder.Property<byte[]>("RowVersion").IsRowVersion();
    }
}
