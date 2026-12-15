using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace ArchitecturalHomework.Controllers;

[ApiController]
[Route("api/orders")]
public class FatController: ControllerBase
{   
    private const float DISCOUNT = 0.1f;

    private readonly IConfiguration _configuration;
    private readonly ILogger<FatController> _logger;
    
    private StoreDbContext _dbContext;

    public FatController(StoreDbContext dbContext, IConfiguration configuration, ILogger<FatController>  logger)
    {
        _dbContext = dbContext;    
        _configuration = configuration;
        _logger = logger;
    }
    
    [HttpGet]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {   
        _logger.LogInformation("Запрошен заказ {OrderId}.", orderId);

        var result =  await _dbContext.Orders.Include(order => order.OrderItems)
            .ThenInclude(orderItem => orderItem.Product)
            .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);
        
        if(result == null)
        {
            _logger.LogWarning("Заказ {OrderId} не найден.", orderId);
            return NotFound();
        }

        List<OrderItemDto> orderItemDtos = new List<OrderItemDto>();
        foreach (OrderItem orderItem in result.OrderItems)
        {
            OrderItemDto itemDto = new OrderItemDto(orderItem.Product.Name, orderItem.Quantity,  orderItem.Price);
            orderItemDtos.Add(itemDto);
        }

        OrderDto orderDto = new OrderDto(result.OrderId, result.CustomerId, result.OrderDate, orderItemDtos.ToArray());
        
        _logger.LogInformation("Заказ {OrderId} получен. Количество позиций: {ItemCount}.",
            result.OrderId, orderItemDtos.Count);

        return Ok(orderDto);
    }
    
    [HttpPost]
    public async Task<IActionResult> Post(CreateOrderRequest createOrderRequest, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Начато оформление заказа покупателя {CustomerId}.", createOrderRequest.CustomerId);

        Customer? customer = await _dbContext.Customers.
            FirstOrDefaultAsync(c => c.CustomerId == createOrderRequest.CustomerId, cancellationToken);

        if (customer == null)
        {   
            _logger.LogError("Customer {CustomerId} not found", createOrderRequest.CustomerId);
            return BadRequest("Customer not found");
        }

        if (createOrderRequest.OrderItems.Count == 0)
        {
            _logger.LogError("Order items not found");
            return BadRequest("Order items not found");
        }
        
        HashSet<Guid> productIds = [];
        decimal purePrice = decimal.Zero;
        
        foreach (CreateOrderItemRequest orderItem in createOrderRequest.OrderItems)
        {   
            if(orderItem is null)
            {
                _logger.LogWarning("Заказ покупателя {CustomerId} отклонён: передана пустая позиция.",
                    createOrderRequest.CustomerId);
                return BadRequest("Order item not found");
            }

            if (orderItem.ProductId == Guid.Empty)
            {
                _logger.LogWarning("Заказ покупателя {CustomerId} отклонён: идентификатор товара пуст.",
                    createOrderRequest.CustomerId);
                return BadRequest("ProductId can't be empty.");
            }


            if (!await _dbContext.Products.AnyAsync(p => p.ProductId == orderItem.ProductId, cancellationToken))
            {   
                _logger.LogError("Product {ProductId} not found", orderItem.ProductId);
                return BadRequest("Product not found");
            }

            if (orderItem.Quantity <= 0)
            {   
                _logger.LogError("Quantity must be greater than zero");
                return BadRequest("Quantity must be greater than zero");
            }


            if (!productIds.Add(orderItem.ProductId))
            {
                _logger.LogError("A product can only occur once in an order");
                return BadRequest("A product can only occur once in an order");
            }
            
            Product product = await _dbContext.Products.FirstAsync(p => p.ProductId == orderItem.ProductId, 
               cancellationToken);

            if (product.Quantity < orderItem.Quantity)
            {
                _logger.LogError("The number in the order {orderQuantity} exceeds the number in the store {productQuantity}.", 
                    orderItem.Quantity, product.Quantity);
                return Conflict("There isn’t enough stock in the store");
            }
            
            purePrice += orderItem.Quantity * product.Price;
            _logger.LogDebug("Проверена позиция товара {ProductId}: количество {Quantity}, цена {UnitPrice}.",
                product.ProductId, orderItem.Quantity, product.Price);
        }
        
        decimal finalPrice = purePrice * (decimal)(1-DISCOUNT);
        _logger.LogInformation(
            "Рассчитана стоимость заказа покупателя {CustomerId}: до скидки {Subtotal}, доля скидки {DiscountRate}, итог {FinalPrice}.",
            customer.CustomerId, purePrice, DISCOUNT, finalPrice);
        
        if(customer.Balance < finalPrice)
        {
            _logger.LogWarning("Заказ покупателя {CustomerId} отклонён: недостаточно средств для суммы {FinalPrice}.",
                customer.CustomerId, finalPrice);
            return Conflict("There isn’t enough money in the balance");
        }
        
        Order order = new Order
        {
            CustomerId = customer.CustomerId,
            OrderId = Guid.NewGuid(),
            OrderDate = DateTimeOffset.UtcNow
        };

        List<OrderItem> orderItems = new List<OrderItem>();

        foreach (CreateOrderItemRequest orderItemRequest in createOrderRequest.OrderItems)
        {   
            Product product = await _dbContext.Products.FirstAsync(p => p.ProductId == orderItemRequest.ProductId, 
                cancellationToken);

            OrderItem orderItem = new OrderItem()
            {
                ProductId = orderItemRequest.ProductId,
                Quantity = orderItemRequest.Quantity,
                OrderId = order.OrderId,
                Order = order,
                Product = product,
                Price = product.Price
            };
            
            product.Quantity -=  (uint)orderItem.Quantity;
            _logger.LogDebug("Подготовлено списание товара {ProductId} для заказа {OrderId}: количество {Quantity}, остаток {RemainingQuantity}.",
                product.ProductId, order.OrderId, orderItem.Quantity, product.Quantity);
            orderItems.Add(orderItem);
        }
        
        order.OrderItems = orderItems;
        
        _dbContext.Orders.Add(order);
        _dbContext.OrderItems.AddRange(orderItems);
        
        customer.Balance -= finalPrice;
        
        _logger.LogInformation("Сохранение заказа {OrderId} покупателя {CustomerId}: позиций {ItemCount}, сумма {FinalPrice}.",
            order.OrderId, customer.CustomerId, orderItems.Count, finalPrice);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Заказ {OrderId} сохранён в БД.", order.OrderId);
        
        //_logger.LogInformation("Подготовка уведомления о создании заказа {OrderId}.", order.OrderId);
        //var message = new MimeMessage();
        //message.From.Add(MailboxAddress.Parse(_configuration["Smtp:Email"]!));
        //message.To.Add(MailboxAddress.Parse("vlasovegorvazhnoe@gmail.com"));
        //message.Subject = "Order Created";
        //message.Body = new TextPart("plain")
        //{
        //    Text = $"Order created: {finalPrice}"
        //};

        //using (var client = new SmtpClient())
        //{
        //    _logger.LogDebug("Подключение к SMTP для уведомления о заказе {OrderId}.", order.OrderId);
        //    await client.ConnectAsync(
        //        _configuration["Smtp:Host"],
        //        _configuration.GetValue<int>("Smtp:Port"),
        //        SecureSocketOptions.StartTls,
        //        cancellationToken);
        //    
        //    _logger.LogInformation("Отправка уведомления о создании заказа {OrderId}.", order.OrderId);
        //    await client.SendAsync(message, cancellationToken);
        //    _logger.LogInformation("Уведомление о создании заказа {OrderId} отправлено.", order.OrderId);
        //    await client.DisconnectAsync(true, cancellationToken);
        //    _logger.LogDebug("Соединение с SMTP для заказа {OrderId} закрыто.", order.OrderId);
        //}
        
        
        _logger.LogInformation("Оформление заказа {OrderId} завершено.", order.OrderId);
        return Ok(order.OrderId);
    }
}
