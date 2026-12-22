using ArchitecturalHomework.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace ArchitecturalHomework.Configuration;

public class CustomersConfiguration: IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(c => c.CustomerId);
        
        builder.Property(c => c.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(c => c.LastName).IsRequired().HasMaxLength(50);
        
        builder.Property(c => c.Email).IsRequired().HasMaxLength(50);
        
        builder.Property(c => c.Balance).IsConcurrencyToken();
        
        builder.ToTable(table => table.HasCheckConstraint("CK_Customers_Balance_Min", "\"Balance\" >= 0"));
    }
}