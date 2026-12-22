using ArchitecturalHomework.Configuration;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Saga;
using Microsoft.EntityFrameworkCore;
using OrderSagaConfiguration = ArchitecturalHomework.Configuration.OrderSagaConfiguration;

namespace ArchitecturalHomework;

public class StoreDbContext: DbContext
{
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<OutboxMessage>  OutboxMessages { get; set; }
    public DbSet<InboxMessage> InboxMessages { get; set; }
    public DbSet<OrderSaga> OrderSagas { get; set; }
    
    private readonly IConfiguration _configuration;
    
    public StoreDbContext(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder builder)
    {
        builder.UseNpgsql(_configuration.GetConnectionString(nameof(StoreDbContext)));
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfiguration(new CustomersConfiguration());
        builder.ApplyConfiguration(new ProductsConfiguration());
        builder.ApplyConfiguration(new OrdersConfiguration());
        builder.ApplyConfiguration(new OrderItemsConfiguration());
        builder.ApplyConfiguration(new OutboxMessageConfiguration());
        builder.ApplyConfiguration(new InboxMessageConfiguration());
        builder.ApplyConfiguration(new OrderSagaConfiguration());
        
        base.OnModelCreating(builder);
    }
}