using ArchitecturalHomework.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArchitecturalHomework.Configuration;

public class ProductsConfiguration: IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.ProductId);
        
        builder.Property(p => p.Price).IsRequired();
        builder.Property(p => p.Quantity).IsRequired().IsConcurrencyToken();
        
        builder.Property(p=> p.Name).IsRequired().HasMaxLength(50);
        
        builder.ToTable(table => table.HasCheckConstraint("CK_Products_Quantity_Min", "\"Quantity\" >= 0"));
        builder.ToTable(table => table.HasCheckConstraint("CK_Products_Price_Min", "\"Price\" >= 0"));
    }
}