using ArchitecturalHomework.Models;

namespace ArchitecturalHomework.DTO;

public record CreateOrderResult(Order? Order = null, CreateOrderError ErrorCode = CreateOrderError.None);

public enum CreateOrderError
{
    None,
    InvalidRequest,
    CustomerNotFound,
    ProductNotFound,
    InsufficientStock,
    InsufficientFundsOnBalance
}
