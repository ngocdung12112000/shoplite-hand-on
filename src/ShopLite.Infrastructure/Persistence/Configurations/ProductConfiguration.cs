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
    }
}
