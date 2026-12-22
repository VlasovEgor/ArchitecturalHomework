using ArchitecturalHomework.Saga;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArchitecturalHomework.Configuration;

public class OrderSagaEntityConfiguration : IEntityTypeConfiguration<OrderSaga>
{
    public void Configure(EntityTypeBuilder<OrderSaga> builder)
    {
        builder.HasKey(s => s.OrderId);

        builder.Property(s => s.PaymentMethod).IsRequired();
        builder.Property(s => s.FinalPrice);
        builder.Property(s => s.State).HasConversion<string>().IsConcurrencyToken();

        builder.HasIndex(s => new { s.State, s.UpdatedAt });
    }
}