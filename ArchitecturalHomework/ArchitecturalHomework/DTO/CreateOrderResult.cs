using ArchitecturalHomework.Models;

namespace ArchitecturalHomework.DTO;

public record CreateOrderResult(Order? Order = null, CreateOrderError ErrorCode = CreateOrderError.None,
    string? ErrorMessage = null);

public enum CreateOrderError
{
    None,
    InvalidRequest,
    CustomerNotFound,
    ProductNotFound,
    InsufficientStock,
    InsufficientFundsOnBalance,
    PaymentFailed,
    UnknownPaymentMethod,
    PaymentDeclined
}
