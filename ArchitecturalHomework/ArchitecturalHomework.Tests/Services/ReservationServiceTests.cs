using ArchitecturalHomework.Models;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace ArchitecturalHomework.Tests.Services;

public class ReservationServiceTests
{
    private readonly Mock<IOrderRepository> _repositoryMock = new();
    private readonly Mock<ILogger<ReservationService>> _loggerMock = new();
    
    private readonly ReservationService _service;

    public ReservationServiceTests()
    {
        _service = new ReservationService(_repositoryMock.Object, _loggerMock.Object);
    }
    
    [Fact]
    public async Task Reservation_WhenOrderNotFound_ShouldReturnFalse()
    {
        Guid orderId = Guid.NewGuid();

        _repositoryMock.Setup(r =>
            r.TryGetOrder(orderId, It.IsAny<CancellationToken>())).ReturnsAsync((Order?)null);
        
        bool result = await _service.Reservation(orderId, CancellationToken.None);
        
        Assert.False(result);
    }
    
    [Fact]
    public async Task Reservation_WhenStockIsSufficient_ShouldDecreaseQuantity()
    {
        Guid orderId = Guid.NewGuid();

        Product product = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 10
        };

        Order order = new Order
        {
            OrderId = orderId,
            OrderItems = new List<OrderItem>()
            { 
                new OrderItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 3
                }
            }
        };

        _repositoryMock.Setup(r => 
                r.TryGetOrder(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        
        bool result = await _service.Reservation(orderId, CancellationToken.None);
        
        Assert.True(result);
        Assert.Equal(7u, product.Quantity);
    }

    [Fact]
    public async Task Reservation_WhenStockIsUnsufficient_ShouldReturnFalse()
    {
        Guid orderId = Guid.NewGuid();

        Product product = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 5
        };

        Order order = new Order()
        {
            OrderId = orderId,
            OrderItems = new List<OrderItem>()
            {
                new OrderItem()
                {
                    OrderId = orderId,
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 10
                }
            }
        };
        
        _repositoryMock.Setup(r => 
            r.TryGetOrder(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        
        bool result = await _service.Reservation(orderId, CancellationToken.None);
        
        Assert.False(result);
        Assert.Equal(5u, product.Quantity);
    }
    
    [Fact]
    public async Task Reservation_WhenSecondProductIsInsufficient_ShouldNotChangeAnyQuantity()
    {

        Guid orderId = Guid.NewGuid();

        Product firstProduct = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 10
        };

        Product secondProduct = new Product
        {
            ProductId = Guid.NewGuid(),
            Quantity = 2
        };

        Order order = new Order
        {
            OrderId = orderId,
            OrderItems = new List<OrderItem>()
            {  
                new OrderItem
                {
                    ProductId = firstProduct.ProductId,
                    Product = firstProduct,
                    Quantity = 3
                },
                new OrderItem
                {
                    ProductId = secondProduct.ProductId,
                    Product = secondProduct,
                    Quantity = 5
                }
            }
        };

        _repositoryMock
            .Setup(r => r.TryGetOrder(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);


        bool result = await _service.Reservation(orderId, CancellationToken.None);
        
        Assert.False(result);
        Assert.Equal(10u, firstProduct.Quantity);
        Assert.Equal(2u, secondProduct.Quantity);
    }
    
    [Fact]
    public async Task ReleaseReservation_WhenOrderExists_ShouldRestoreQuntity()
    {
        Guid orderId = Guid.NewGuid();

        Product product = new Product()
        {
            ProductId = Guid.NewGuid(),
            Quantity = 7
        };

        Order order = new Order
        {
            OrderId = orderId,
            OrderItems = new List<OrderItem>()
            {
                new OrderItem()
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 3
                }
            }
        };
        
        _repositoryMock.Setup(r => 
            r.TryGetOrder(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        
        bool result = await _service.ReleaseReservation(orderId, CancellationToken.None);
        
        Assert.True(result);
        Assert.Equal(10u, product.Quantity);
    }
    
    [Fact]
    public async Task ReleaseReservation_WhenOrderNotFound_ShouldReturnFalse()
    {
        Guid orderId = Guid.NewGuid();

        _repositoryMock.Setup(r => 
                r.TryGetOrder(orderId, It.IsAny<CancellationToken>())).ReturnsAsync((Order?)null);
        
        bool result = await _service.ReleaseReservation(orderId, CancellationToken.None);
        
        Assert.False(result);
    }
    
    
    
}