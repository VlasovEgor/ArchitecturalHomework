using System.ComponentModel.DataAnnotations;
using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Services;

namespace ArchitecturalHomework.Controllers;

using Microsoft.AspNetCore.Mvc;


[ApiController]
[Route("api/orders")]
public class StoreController: ControllerBase
{
    private readonly PurchaseService _purchaseService;
    private readonly ILogger<StoreController> _logger;
    
    public StoreController(PurchaseService purchaseService, ILogger<StoreController> logger)
    {
        _purchaseService = purchaseService;
        _logger = logger;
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

        OrderDto orderDto = new OrderDto(result.OrderId, result.CustomerId, result.OrderDate, orderItemDtos.ToArray());
        
        _logger.LogInformation("Order {OrderId} retrieved. Item count: {ItemCount}.",
            result.OrderId, orderItemDtos.Count);

        return Ok(orderDto);
    }

    [HttpPost]
    public async Task<IActionResult> Post(CreateOrderRequest createOrderRequest, CancellationToken cancellationToken)
    {   
        if (createOrderRequest.Validate(new ValidationContext(createOrderRequest)).Any())
           return BadRequest();
        
        CreateOrderResult result = await _purchaseService.CreateOrder(createOrderRequest, cancellationToken);

        if(result.ErrorCode != CreateOrderError.None)
            return BadRequest(result.ErrorCode);
        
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
            orderItemDtos.ToArray());
        
        return Ok(orderDto);
    }
}
