namespace ArchitecturalHomework.Payment;

public class PaymentResult
{
    public PaymentError ErrorCode { get; init; }
    public bool IsSuccessful => ErrorCode == PaymentError.None;
    public string? ErrorMessage => ErrorCode switch
    {
        PaymentError.None => null,
        PaymentError.CustomerNotFound => "Customer not found.",
        PaymentError.InsufficientFunds => "Insufficient funds to complete the payment.",
        PaymentError.UnknownPaymentMethod => "The requested payment method is not supported.",
        PaymentError.ProviderDeclined => "The payment provider declined the payment.",
        _ => "Payment failed."
    };
}

public enum PaymentError
{
    None,
    CustomerNotFound,
    InsufficientFunds,
    UnknownPaymentMethod,
    ProviderDeclined
}
