using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;

namespace ArchitecturalHomework.Services;

public class PurchaseService
{
    private readonly IOrderRepository _storeRepository;
    private readonly DiscountService _discountService;
    private readonly PaymentService _paymentService;
    private readonly ILogger<PurchaseService> _logger;

    public PurchaseService(IOrderRepository storeRepository, DiscountService discountService, ILogger<PurchaseService>
        logger, PaymentService paymentService)
    {
        _storeRepository = storeRepository;
        _discountService = discountService;
        _logger = logger;
        _paymentService = paymentService;
    }

    public async Task<CreateOrderResult> CreateOrder(CreateOrderRequest createOrderRequest, CancellationToken cancellationToken)
    {
        var customer = await _storeRepository.TryGetCustomer(createOrderRequest.CustomerId, cancellationToken);
        if (customer is null)
            return new CreateOrderResult(ErrorCode: CreateOrderError.CustomerNotFound);

        var (purePrice, errorCode) = await ValidateItemsAndCalculateSubtotalAsync(createOrderRequest.OrderItems, cancellationToken);
        if (errorCode != CreateOrderError.None)
            return new CreateOrderResult(ErrorCode: errorCode);

        decimal finalPrice = CalculateFinalPrice(customer.CustomerId, purePrice);
        
        PaymentResult result = await _paymentService.Pay(customer.CustomerId, finalPrice, createOrderRequest.PaymentMethod, 
            cancellationToken);
        
        if (result.IsSuccessful == false)
        {
            CreateOrderError createOrderError = result.ErrorCode switch
            {
                PaymentError.CustomerNotFound => CreateOrderError.CustomerNotFound,
                PaymentError.InsufficientFunds => CreateOrderError.InsufficientFundsOnBalance,
                PaymentError.UnknownPaymentMethod => CreateOrderError.UnknownPaymentMethod,
                PaymentError.ProviderDeclined => CreateOrderError.PaymentDeclined,
                _ => CreateOrderError.PaymentFailed
            };

            return new CreateOrderResult(ErrorCode: createOrderError, ErrorMessage: result.ErrorMessage);
        }
        
        Order order = await PrepareOrderAsync(customer.CustomerId, createOrderRequest.OrderItems, cancellationToken);
        
        OutboxMessage message = new OutboxMessage()
        {
            Id = Guid.NewGuid(),
            Payload = order.OrderId.ToString(),
            OccuredOn = DateTimeOffset.UtcNow
        };
        
        await _storeRepository.CreateOrder(order, message, cancellationToken);
        
        return new CreateOrderResult(order);
    }

    private async Task<(decimal Subtotal, CreateOrderError ErrorCode)> ValidateItemsAndCalculateSubtotalAsync(
        List<CreateOrderItemRequest> requestedItems, CancellationToken cancellationToken)
    {
        decimal purePrice = decimal.Zero;

        foreach (CreateOrderItemRequest orderItem in requestedItems)
        {
            Product? product = await _storeRepository.TryGetProduct(orderItem.ProductId, cancellationToken);
            if (product is null)
            {
                _logger.LogError("Product {ProductId} not found", orderItem.ProductId);
                return (purePrice, CreateOrderError.ProductNotFound);
            }

            if (product.Quantity < orderItem.Quantity)
            {
                _logger.LogError(
                    "The number in the order {orderQuantity} exceeds the number in the store {productQuantity}.",
                    orderItem.Quantity, product.Quantity);
                return (purePrice, CreateOrderError.InsufficientStock);
            }

            purePrice += orderItem.Quantity * product.Price;
            _logger.LogDebug("Validated product {ProductId}: quantity {Quantity}, unit price {UnitPrice}.",
                product.ProductId, orderItem.Quantity, product.Price);
        }


        return (purePrice, CreateOrderError.None);
    }

    private decimal CalculateFinalPrice(Guid customerId, decimal purePrice)
    {
        decimal finalPrice = _discountService.Calculation(purePrice);

        _logger.LogInformation(
            "Calculated order total for customer {CustomerId}: subtotal {Subtotal}, final price {FinalPrice}.",
            customerId, purePrice, finalPrice);

        return finalPrice;
    }

    private async Task<Order> PrepareOrderAsync(Guid customerId, List<CreateOrderItemRequest> requestedItems,
        CancellationToken cancellationToken)
    {
        Order order = new Order
        {
            CustomerId = customerId,
            OrderId = Guid.NewGuid(),
            OrderDate = DateTimeOffset.UtcNow
        };

        List<OrderItem> orderItems = new List<OrderItem>();

        foreach (CreateOrderItemRequest orderItemRequest in requestedItems)
        {
            Product? product = await _storeRepository.TryGetProduct(orderItemRequest.ProductId, cancellationToken);

            OrderItem orderItem = new OrderItem()
            {
                ProductId = orderItemRequest.ProductId,
                Quantity = orderItemRequest.Quantity,
                OrderId = order.OrderId,
                Order = order,
                Product = product!,
                Price = product!.Price
            };

           // product.Quantity -= (uint)orderItem.Quantity;
           // _logger.LogDebug(
           //     "Prepared stock deduction for product {ProductId}, order {OrderId}: quantity {Quantity}, remaining " +
           // "quantity {RemainingQuantity}.",
           //     product.ProductId, order.OrderId, orderItem.Quantity, product.Quantity);
            orderItems.Add(orderItem);
        }

        order.OrderItems = orderItems;
        return order;
    }

    public async Task<Order?> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
       return await _storeRepository.TryGetOrder(orderId, cancellationToken);
    }
}
