namespace ArchitecturalHomework.Payment;

public class PaymentRouter
{
    private readonly IServiceProvider _serviceProvider;

    public PaymentRouter(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public IPaymentProvider? PaymentProvider(string providerKey) =>
        string.IsNullOrWhiteSpace(providerKey)
            ? null
            : _serviceProvider.GetKeyedService<IPaymentProvider>(providerKey);
}
