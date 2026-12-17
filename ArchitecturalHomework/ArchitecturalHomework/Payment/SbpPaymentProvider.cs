namespace ArchitecturalHomework.Payment;

public class SbpPaymentProvider:IPaymentProvider
{
    public string Name => "Sbp";
    private readonly ILogger<SbpPaymentProvider> _logger;
    
    public SbpPaymentProvider(ILogger<SbpPaymentProvider> logger)
    {
        _logger = logger;
    }
    
    public async Task<PaymentResult> ChargeAsync()
    {   
        await Task.Delay(500);
        _logger.LogInformation("The sbp payment was successful.");
        return new PaymentResult();
            
    }
}
