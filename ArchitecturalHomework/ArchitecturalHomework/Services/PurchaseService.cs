using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using System.Text.Json;
using ArchitecturalHomework.Saga;

namespace ArchitecturalHomework.Services;

public class PurchaseService
{
    private readonly IOrderRepository _storeRepository;
    private readonly DiscountService _discountService;
    private readonly ILogger<PurchaseService> _logger;
    private readonly IOrderSagaRepository _sagaRepository;

    public PurchaseService(IOrderRepository storeRepository, DiscountService discountService, ILogger<PurchaseService>
        logger, IOrderSagaRepository sagaRepository)
    {
        _storeRepository = storeRepository;
        _discountService = discountService;
        _logger = logger;
        _sagaRepository = sagaRepository;
    }

    public async Task<CreateOrderResult> CreateOrder(CreateOrderRequest createOrderRequest, CancellationToken cancellationToken)
    {
        Customer? customer = await _storeRepository.TryGetCustomer(createOrderRequest.CustomerId, cancellationToken);
        if (customer is null)
            return new CreateOrderResult(ErrorCode: CreateOrderError.CustomerNotFound);
        
        Guid[] productIds = createOrderRequest.OrderItems.Select(item => item.ProductId).ToArray();
        Dictionary<Guid, Product> products = (await _storeRepository.GetProductsByIds(productIds, cancellationToken)).ToDictionary(p => p.ProductId);
        
        var (purePrice, errorCode) = ValidateItemsAndCalculateSubtotalAsync(createOrderRequest.OrderItems, products);
        if (errorCode != CreateOrderError.None)
            return new CreateOrderResult(ErrorCode: errorCode);

        decimal finalPrice = CalculateFinalPrice(customer.CustomerId, purePrice);
        
        Order order = PrepareOrderAsync(customer.CustomerId, createOrderRequest.OrderItems, products);
        
        OrderCreated orderCreated = new OrderCreated(order.OrderId, customer.CustomerId, finalPrice,
            createOrderRequest.PaymentMethod);
        
        OutboxMessage message = new OutboxMessage()
        {
            Id = Guid.NewGuid(),
            Payload = JsonSerializer.Serialize(orderCreated),
            OccuredOn = DateTimeOffset.UtcNow
        };
        
        await _storeRepository.CreateOrder(order, message, cancellationToken);
        
        return new CreateOrderResult(order);
    }

    private (decimal Subtotal, CreateOrderError ErrorCode) ValidateItemsAndCalculateSubtotalAsync(
        List<CreateOrderItemRequest> requestedItems, Dictionary<Guid, Product> products)
    {
        decimal purePrice = 0;

        foreach (CreateOrderItemRequest orderItem in requestedItems)
        {
            if (!products.TryGetValue(orderItem.ProductId, out var product))
                return (purePrice, CreateOrderError.ProductNotFound);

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

    private Order PrepareOrderAsync(Guid customerId, List<CreateOrderItemRequest> requestedItems,
        Dictionary<Guid, Product> products)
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
            Product product = products[orderItemRequest.ProductId];

            OrderItem orderItem = new OrderItem()
            {
                ProductId = orderItemRequest.ProductId,
                Quantity = orderItemRequest.Quantity,
                OrderId = order.OrderId,
                Order = order,
                Product = product!,
                Price = product!.Price
            };
            
            orderItems.Add(orderItem);
        }

        order.OrderItems = orderItems;
        return order;
    }

    public async Task<Order?> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
       return await _storeRepository.TryGetOrder(orderId, cancellationToken);
    }
    
    public async Task<OrderStatus> GetOrderStatus(Guid orderId, CancellationToken token)
    {
        OrderSaga? saga = await _sagaRepository.GetSaga(orderId, token);

        return saga?.OrderStatus ?? OrderStatus.Pending;
    }
}
