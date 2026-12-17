namespace ArchitecturalHomework.Payment;

public class PayPalPaymentProvider:IPaymentProvider
{
    public string Name => "PayPal";
    
    private readonly ILogger<PayPalPaymentProvider> _logger;
    
    public PayPalPaymentProvider(ILogger<PayPalPaymentProvider> logger)
    {
        _logger = logger;
    }
    
    public async Task<PaymentResult> ChargeAsync()
    {   
        await Task.Delay(500);
        _logger.LogInformation("The payPal payment was successful.");
        return new PaymentResult();
            
    }
}
