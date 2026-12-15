using ArchitecturalHomework.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArchitecturalHomework.Configuration;

public class OrderItemsConfiguration:IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(oi => new { oi.OrderId, oi.ProductId });
        
        builder.Property(oi => oi.Price).IsRequired();
        builder.Property(oi => oi.Quantity).IsRequired();
        
        builder.HasOne(oi => oi.Order).WithMany(o => o.OrderItems).HasForeignKey(oi => oi.OrderId);
        builder.HasOne(oi => oi.Product).WithMany(p=>p.OrderItems).HasForeignKey(oi => oi.ProductId);

        builder.ToTable(table => table.HasCheckConstraint("CK_Order_Items_Quantity_Min", "\"Quantity\" > 0"));
        builder.ToTable(table => table.HasCheckConstraint("CK_Order_Items_Price_Min", "\"Price\" >= 0"));
    }
}