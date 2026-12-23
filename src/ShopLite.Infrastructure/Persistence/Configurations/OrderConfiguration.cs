using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopLite.Domain.Orders;

namespace ShopLite.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.CustomerId); // no setter, so it must be named to be mapped

        // Text instead of 0/1/2, so a person reading the table sees "Placed".
        // Also a concurrency token: EF adds "AND Status = @statusIRead" to the UPDATE. Of two requests
        // cancelling the same order at once, the second matches 0 rows, so stock is returned only once.
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        builder.Property(order => order.Discount).HasPrecision(18, 2);

        // Calculated from the lines and the discount. Storing them would let them disagree.
        builder.Ignore(order => order.Subtotal);
        builder.Ignore(order => order.Total);

        // OrderLine has no identity of its own and never lives outside an order, so it is OWNED:
        // its own table, a foreign key to the order, and a hidden Id column to make each row unique.
        builder.OwnsMany(order => order.Lines, lines =>
        {
            lines.ToTable("OrderLines");
            lines.WithOwner().HasForeignKey("OrderId");
            lines.Property<int>("Id"); // shadow property: exists in the table, not in the C# class
            lines.HasKey("Id");

            lines.Property(line => line.ProductId);
            lines.Property(line => line.Quantity);
            lines.Property(line => line.UnitPrice).HasPrecision(18, 2);
            lines.Ignore(line => line.LineTotal);
        });

        // Lines is a read-only view of the private _lines list, so EF must fill the field, not the property.
        builder.Navigation(order => order.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
