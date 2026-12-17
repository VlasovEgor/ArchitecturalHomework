namespace ArchitecturalHomework.Payment;

public interface IPaymentProvider
{
    string Name { get; }
    Task<PaymentResult> ChargeAsync();
}