using ArchitecturalHomework.Models;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;

namespace ArchitecturalHomework.Services;

public interface IPaymentService
{
    Task<PaymentResult> Pay(Guid customerId, decimal finalPrice, string paymentMethod, CancellationToken cancellationToken);
    Task<bool> Refund(Guid customerId, decimal amount, CancellationToken token);
}

public class PaymentService: IPaymentService
{   
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentService> _logger;
    private readonly PaymentRouter _router;
    
    public PaymentService(IOrderRepository orderRepository, ILogger<PaymentService> logger, PaymentRouter router)
    {
        _orderRepository = orderRepository;
        _logger = logger;
        _router = router;
    }
    
    public async Task<PaymentResult> Pay(Guid customerId, decimal finalPrice, string paymentMethod, 
        CancellationToken cancellationToken)
    {
        Customer? customer = await _orderRepository.TryGetCustomer(customerId, cancellationToken);
        if (customer == null)
            return new PaymentResult() { ErrorCode = PaymentError.CustomerNotFound };
        
        if (CheckCanAfford(customer, finalPrice) == false)
            return new PaymentResult() { ErrorCode = PaymentError.InsufficientFunds };
        
        IPaymentProvider? provider = _router.PaymentProvider(paymentMethod);

        if (provider is null)
            return new PaymentResult() { ErrorCode = PaymentError.UnknownPaymentMethod };

        PaymentResult result = await provider.ChargeAsync();

        if (result.IsSuccessful)
            customer.Balance -= finalPrice;
        
        return result;
    }
    
    private bool CheckCanAfford(Customer customer, decimal finalPrice)
    {
        if (customer.Balance >= finalPrice) 
            return true;
        
        _logger.LogWarning("Order for customer {CustomerId} rejected: insufficient funds for total {FinalPrice}.",
            customer.CustomerId, finalPrice);
        return false;
    }
    
    public async Task<bool> Refund(Guid customerId, decimal amount, CancellationToken token)
    {
        Customer? customer = await _orderRepository.TryGetCustomer(customerId, token);

        if (customer == null)
        {
            _logger.LogError("Customer {CustomerId} not found", customerId);
            return false;
        }

        customer.Balance += amount;

        return true;
    }
}
