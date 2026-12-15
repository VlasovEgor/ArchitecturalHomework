namespace ArchitecturalHomework.Models;

public class Order
{
   public Guid OrderId { get; set; }
   public Guid CustomerId { get; set; }
   public DateTimeOffset OrderDate { get; init; }

   public List<OrderItem> OrderItems { get; set; } = [];
   public Customer Customer { get; set; }

}