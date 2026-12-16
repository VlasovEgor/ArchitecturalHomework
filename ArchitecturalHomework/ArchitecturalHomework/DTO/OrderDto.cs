namespace ArchitecturalHomework.DTO;


public record OrderDto(Guid OrderId, Guid CustomerId, DateTimeOffset OrderDate, params OrderItemDto[] OrderItems);