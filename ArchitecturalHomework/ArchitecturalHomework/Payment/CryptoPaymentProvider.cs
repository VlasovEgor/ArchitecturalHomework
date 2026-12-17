namespace ArchitecturalHomework.Payment;

public class CryptoPaymentProvider:IPaymentProvider
{
    public string Name => "Crypto";
    private readonly ILogger<CryptoPaymentProvider> _logger;
    
    public CryptoPaymentProvider(ILogger<CryptoPaymentProvider> logger)
    {
        _logger = logger;
    }
    
    public async Task<PaymentResult> ChargeAsync()
    {   
        await Task.Delay(500);
        _logger.LogInformation("The crypto payment was successful.");
        return new PaymentResult();
            
    }
}
