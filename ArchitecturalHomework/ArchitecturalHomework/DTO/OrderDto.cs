namespace ArchitecturalHomework.DTO;


public record OrderDto(Guid OrdersId, Guid CustomerId, DateTimeOffset OrderDate, params OrderItemDto[] OrderItems);