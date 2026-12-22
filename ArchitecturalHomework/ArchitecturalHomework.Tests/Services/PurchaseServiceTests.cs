using System.Text.Json;
using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Saga;
using ArchitecturalHomework.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace ArchitecturalHomework.Tests.Services;

public class PurchaseServiceTests
{
    private readonly Mock<IOrderRepository> _repositoryMock = new();
    private readonly Mock<IOrderSagaRepository> _sagaRepositoryMock = new();
    private readonly Mock<ILogger<PurchaseService>> _loggerMock = new();

    private readonly PurchaseService _service;

    public PurchaseServiceTests()
    {
        _service = new PurchaseService(_repositoryMock.Object, new DiscountService(),
            _loggerMock.Object, _sagaRepositoryMock.Object);
    }

    [Fact]
    public async Task CreateOrder_WhenCustomerNotFound_ShouldNotCreateOrder()
    {
        CreateOrderRequest request = new CreateOrderRequest
        {
            CustomerId = Guid.NewGuid(),
            PaymentMethod = "Card"
        };

        _repositoryMock.Setup(r =>
            r.TryGetCustomer(request.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync((Customer?)null);

        CreateOrderResult result = await _service.CreateOrder(request, CancellationToken.None);

        Assert.Equal(CreateOrderError.CustomerNotFound, result.ErrorCode);

        _repositoryMock.Verify(r =>
                r.CreateOrder(It.IsAny<Order>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task CreateOrder_WhenProductNotFound_ShouldNotCreateOrder()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid()
        };

        CreateOrderRequest request = new CreateOrderRequest
        {
            CustomerId = customer.CustomerId,
            PaymentMethod = "Card",
            OrderItems = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = Guid.NewGuid(),
                    Quantity = 2
                }
            }
        };

        _repositoryMock.Setup(r =>
            r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        _repositoryMock.Setup(r =>
            r.GetProductsByIds(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Product>());

        CreateOrderResult result = await _service.CreateOrder(request, CancellationToken.None);

        Assert.Equal(CreateOrderError.ProductNotFound, result.ErrorCode);

        _repositoryMock.Verify(r =>
                r.CreateOrder(It.IsAny<Order>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task CreateOrder_WhenInsufficientStock_ShouldNotCreateOrder()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid()
        };

        Product product = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 2,
            Price = 500m
        };

        CreateOrderRequest request = new CreateOrderRequest
        {
            CustomerId = customer.CustomerId,
            PaymentMethod = "Card",
            OrderItems = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = product.ProductId,
                    Quantity = 5
                }
            }
        };

        _repositoryMock.Setup(r =>
            r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        _repositoryMock.Setup(r =>
                r.GetProductsByIds(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Product> { product });

        CreateOrderResult result = await _service.CreateOrder(request, CancellationToken.None);

        Assert.Equal(CreateOrderError.InsufficientStock, result.ErrorCode);

        _repositoryMock.Verify(r =>
                r.CreateOrder(It.IsAny<Order>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task CreateOrder_WhenRequestValid_ShouldCreateOrderAndOutboxMessage()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid()
        };

        Product product = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 10,
            Price = 500m
        };

        CreateOrderRequest request = new CreateOrderRequest
        {
            CustomerId = customer.CustomerId,
            PaymentMethod = "Card",
            OrderItems = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = product.ProductId,
                    Quantity = 2
                }
            }
        };

        _repositoryMock.Setup(r => 
            r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        _repositoryMock.Setup(r => 
            r.GetProductsByIds(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Product> { product });

        Order? savedOrder = null;
        OutboxMessage? savedMessage = null;

        _repositoryMock.Setup(r => 
                r.CreateOrder(It.IsAny<Order>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback<Order, OutboxMessage, CancellationToken>((order, message, token) =>
            {
                savedOrder = order;
                savedMessage = message;
            })
            .Returns(Task.CompletedTask);
        
        CreateOrderResult result = await _service.CreateOrder(request, CancellationToken.None);
        
        Assert.Equal(CreateOrderError.None, result.ErrorCode);

        Assert.NotNull(savedOrder);
        Assert.NotNull(savedMessage);

        Assert.Equal(customer.CustomerId, savedOrder.CustomerId);
        Assert.NotEqual(Guid.Empty, savedOrder.OrderId);

        OrderItem item = Assert.Single(savedOrder.OrderItems);

        Assert.Equal(product.ProductId, item.ProductId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(500m, item.Price);

        Assert.NotEqual(Guid.Empty, savedMessage.Id);
        Assert.Null(savedMessage.ProcessedOn);

        OrderCreated? orderCreated = JsonSerializer.Deserialize<OrderCreated>(savedMessage.Payload);

        Assert.NotNull(orderCreated);
        Assert.Equal(savedOrder.OrderId, orderCreated.OrderId);
        Assert.Equal(customer.CustomerId, orderCreated.CustomerId);
        Assert.Equal(900m, orderCreated.FinalPrice);
        Assert.Equal("Card", orderCreated.PaymentMethod);

        Assert.Equal(10u, product.Quantity);

        _repositoryMock.Verify(r => 
                r.CreateOrder(It.IsAny<Order>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()),
            Times.Once());
    }
    
    [Fact]
    public async Task GetOrderStatus_WhenSagaNotCreated_ShouldReturnPending()
    {
        Guid orderId = Guid.NewGuid();

        _sagaRepositoryMock.Setup(r => 
            r.GetSaga(orderId, It.IsAny<CancellationToken>())).ReturnsAsync((OrderSaga?)null);
        
        OrderStatus result = await _service.GetOrderStatus(orderId, CancellationToken.None);
        
        Assert.Equal(OrderStatus.Pending, result);
    }
}