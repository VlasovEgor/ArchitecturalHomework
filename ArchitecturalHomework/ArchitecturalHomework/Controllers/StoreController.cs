using System.ComponentModel.DataAnnotations;
using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Filters;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Services;

namespace ArchitecturalHomework.Controllers;

using Microsoft.AspNetCore.Mvc;


[ApiController]
[Route("api/orders")]
public class StoreController: ControllerBase
{
    private readonly PurchaseService _purchaseService;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ILogger<StoreController> _logger;
    
    public StoreController(PurchaseService purchaseService, ILogger<StoreController> logger, IIdempotencyStore idempotencyStore)
    {
        _purchaseService = purchaseService;
        _logger = logger;
        _idempotencyStore = idempotencyStore;
    }

    [HttpGet]
    public async Task<IActionResult> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Order {OrderId} requested.", orderId);
        
        var result =  await _purchaseService.GetOrder(orderId, cancellationToken);
        
        if(result == null)
        {
            _logger.LogWarning("Order {OrderId} not found.", orderId);
            return NotFound();
        }

        List<OrderItemDto> orderItemDtos = new List<OrderItemDto>();
        foreach (OrderItem orderItem in result.OrderItems)
        {
            OrderItemDto itemDto = new OrderItemDto(orderItem.Product.Name, orderItem.Quantity,  orderItem.Price);
            orderItemDtos.Add(itemDto);
        }
        
        OrderStatus status = await _purchaseService.GetOrderStatus(orderId, cancellationToken);
        
        OrderDto orderDto = new OrderDto(result.OrderId, result.CustomerId, result.OrderDate, status,
            orderItemDtos.ToArray());
        
        _logger.LogInformation("Order {OrderId} retrieved. Item count: {ItemCount}.",
            result.OrderId, orderItemDtos.Count);

        return Ok(orderDto);
    }

    [HttpPost]
    [TypeFilter<IdempotencyFilter>]
    public async Task<IActionResult> Post([FromHeader(Name = "Idempotency-Key")]string? idempotencyKey,
        CreateOrderRequest createOrderRequest, CancellationToken cancellationToken)
    {   
        CreateOrderResult result = await _purchaseService.CreateOrder(createOrderRequest, cancellationToken);

        if(result.ErrorCode != CreateOrderError.None)
            return BadRequest(new
            {
                Code = result.ErrorCode.ToString(),
                Message = result.ErrorMessage ?? result.ErrorCode switch
                {
                    CreateOrderError.InvalidRequest => "The order request is invalid.",
                    CreateOrderError.CustomerNotFound => "Customer not found.",
                    CreateOrderError.ProductNotFound => "Product not found.",
                    CreateOrderError.InsufficientStock => "Insufficient stock to create the order.",
                    CreateOrderError.InsufficientFundsOnBalance => "Insufficient funds to complete the payment.",
                    CreateOrderError.UnknownPaymentMethod => "The requested payment method is not supported.",
                    CreateOrderError.PaymentDeclined => "The payment provider declined the payment.",
                    _ => "Order creation failed."
                }
            });
        
        List<OrderItemDto> orderItemDtos = new List<OrderItemDto>();
        foreach (OrderItem orderItem in result.Order.OrderItems)
        {
            OrderItemDto itemDto = new OrderItemDto(orderItem.Product.Name, orderItem.Quantity,  orderItem.Price);
            orderItemDtos.Add(itemDto);
        }
        
        OrderDto orderDto = new OrderDto(
            result.Order.OrderId, 
            result.Order.CustomerId, 
            result.Order.OrderDate, 
            OrderStatus.Pending,
            orderItemDtos.ToArray());
        
        _idempotencyStore.SetIdempotencyKey(idempotencyKey, orderDto);
        
        return Accepted(orderDto);
    }
}
