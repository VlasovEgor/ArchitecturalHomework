namespace ArchitecturalHomework.Models;

public class Product
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; } = 0;
    public uint Quantity { get; set; } = 0;
    
    public List<OrderItem> OrderItems { get; set; }
}