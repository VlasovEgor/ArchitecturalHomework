namespace ArchitecturalHomework.Payment;

public class CardPaymentProvider:IPaymentProvider
{
    public string Name => "Card";
    
    private readonly ILogger<CardPaymentProvider> _logger;
    
    public CardPaymentProvider(ILogger<CardPaymentProvider> logger)
    {
        _logger = logger;
    }
    
    public async Task<PaymentResult> ChargeAsync()
    {   
        await Task.Delay(3000);
        
        if (Random.Shared.Next(100) < 30)
            throw new TransientServiceException("Payment provider is temporarily unavailable.");
        
        if (Random.Shared.Next(100) < 30)
        {
            _logger.LogWarning("Payment declined.");

            return new PaymentResult
            {
                ErrorCode = PaymentError.ProviderDeclined
            };
        }

        _logger.LogInformation("Payment successful.");

        return new PaymentResult();
            
    }
}
