using System.ComponentModel.DataAnnotations;
using ArchitecturalHomework.Models;

namespace ArchitecturalHomework.DTO;

public record CreateOrderRequest: IValidatableObject
{
    public Guid CustomerId { get; init; }
    public List<CreateOrderItemRequest> OrderItems { get; init; } = [];
    public string PaymentMethod { get; init; } = string.Empty;
    
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if(CustomerId == Guid.Empty)
            yield return  new ValidationResult("CustomerId cannot be empty", [nameof(CustomerId)]);

        if (OrderItems is null || OrderItems.Count <= 0)
        {
            yield return new ValidationResult("Order must contain at least one item.", [nameof(OrderItems)]);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(PaymentMethod))
        {
            yield return new ValidationResult("PaymentMethod cannot be empty.", [nameof(PaymentMethod)]);
        }
        
        HashSet<Guid> productIds = [];
        for (int i = 0; i < OrderItems.Count; i++)
        {
            CreateOrderItemRequest? item = OrderItems[i];
            string member = $"{nameof(OrderItems)}[{i}]";
            if (item is null)
            {
                yield return new ValidationResult("Order item can't be null.", [member]);
                continue;
            }

            if (item.ProductId == Guid.Empty)
                yield return new ValidationResult("ProductId can't be empty.", [$"{member}.ProductId"]);
            if (item.Quantity <= 0)
                yield return new ValidationResult("Quantity must be greater than zero.", [$"{member}.Quantity"]);
            if (!productIds.Add(item.ProductId))
                yield return new ValidationResult("A product can only occur once in an order.", [$"{member}.ProductId"]);
        }
    }
}
