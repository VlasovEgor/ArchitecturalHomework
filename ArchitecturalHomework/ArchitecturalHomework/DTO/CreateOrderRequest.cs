using ArchitecturalHomework.Models;

namespace ArchitecturalHomework.DTO;

public record CreateOrderRequest
{
    public Guid CustomerId { get; init; }
    public List<CreateOrderItemRequest> OrderItems { get; init; } = [];
}
