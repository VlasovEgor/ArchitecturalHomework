namespace ArchitecturalHomework.DTO;


public record OrderDto(Guid OrderId, Guid CustomerId, DateTimeOffset OrderDate, OrderStatus Status, params 
    OrderItemDto[] OrderItems);