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
        _logger.LogInformation("The card payment was successful.");
        return new PaymentResult();
            
    }
}
