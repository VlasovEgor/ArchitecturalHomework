using ArchitecturalHomework.Models;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace ArchitecturalHomework.Tests.Services;

public class PaymentServiceTests: IDisposable
{
    private readonly Mock<IOrderRepository> _repositoryMock = new();
    private readonly Mock<IPaymentProvider> _providerMock = new();
    private readonly Mock<ILogger<PaymentService>> _loggerMock = new();
    
    private readonly ServiceProvider _serviceProvider;
    private readonly PaymentService _service;

    public PaymentServiceTests()
    {
        ServiceCollection services = new ServiceCollection();
        
        services.AddKeyedSingleton<IPaymentProvider>("Card", _providerMock.Object);
        
        _serviceProvider = services.BuildServiceProvider();
        
        PaymentRouter router = new PaymentRouter(_serviceProvider);
        
        _service = new PaymentService(_repositoryMock.Object, _loggerMock.Object, router);
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
    }
    
    [Fact]
    public async Task Pay_WhenCustomerNotFound_ShouldReturnCustomerNotFound()
    {
        Guid customerId = Guid.NewGuid();

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customerId, It.IsAny<CancellationToken>())).ReturnsAsync((Customer?)null);
        
        PaymentResult result = await _service.Pay(customerId, 500m, "Card", CancellationToken.None);
        
        Assert.False(result.IsSuccessful);
        Assert.Equal(PaymentError.CustomerNotFound, result.ErrorCode);

        _providerMock.Verify(p => p.ChargeAsync(), Times.Never);
    }
    
    [Fact]
    public async Task Pay_WhenInsufficientFunds_ShouldNotChargeCustomer()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            Balance = 100m
        };

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);
        
        PaymentResult result = await _service.Pay(customer.CustomerId, 500m, "Card", CancellationToken.None);
        
        Assert.False(result.IsSuccessful);
        Assert.Equal(PaymentError.InsufficientFunds, result.ErrorCode);
        Assert.Equal(100m, customer.Balance);

        _providerMock.Verify(p => p.ChargeAsync(), Times.Never());
    }
    
    [Fact]
    public async Task Pay_WhenPaymentMethodUnknown_ShouldReturnUnknownPaymentMethod()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            Balance = 1000m
        };

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);
        
        PaymentResult result = await _service.Pay(customer.CustomerId, 500m, "Bitcoin", CancellationToken.None);
        
        Assert.False(result.IsSuccessful);
        Assert.Equal(PaymentError.UnknownPaymentMethod, result.ErrorCode);
        Assert.Equal(1000m, customer.Balance);

        _providerMock.Verify(p => p.ChargeAsync(), Times.Never());
    }
    
    [Fact]
    public async Task Pay_WhenPaymentSuccessful_ShouldDecreaseBalance()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            Balance = 1000m
        };

        _repositoryMock.Setup(r => 
            r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        _providerMock.Setup(p => p.ChargeAsync()).ReturnsAsync(new PaymentResult());
        
        PaymentResult result = await _service.Pay(customer.CustomerId, 500m, "Card", CancellationToken.None);
        
        Assert.True(result.IsSuccessful);
        Assert.Equal(500m, customer.Balance);

        _providerMock.Verify(p => p.ChargeAsync(), Times.Once());
    }
    
    [Fact]
    public async Task Pay_WhenProviderDeclines_ShouldNotDecreaseBalance()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            Balance = 1000m
        };

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        _providerMock.Setup(p => p.ChargeAsync())
            .ReturnsAsync(new PaymentResult
            {
                ErrorCode = PaymentError.ProviderDeclined
            });
        
        PaymentResult result = await _service.Pay(customer.CustomerId, 500m, "Card", CancellationToken.None);
        
        Assert.False(result.IsSuccessful);
        Assert.Equal(PaymentError.ProviderDeclined, result.ErrorCode);
        Assert.Equal(1000m, customer.Balance);

        _providerMock.Verify(p => p.ChargeAsync(), Times.Once());
    }
    
    [Fact]
    public async Task Refund_WhenCustomerExists_ShouldIncreaseBalance()
    {
        Customer customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            Balance = 500m
        };

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customer.CustomerId, It.IsAny<CancellationToken>())).ReturnsAsync(customer);
        
        bool result = await _service.Refund(customer.CustomerId, 500m, CancellationToken.None);
        
        Assert.True(result);
        Assert.Equal(1000m, customer.Balance);
    }
    
    [Fact]
    public async Task Refund_WhenCustomerNotFound_ShouldReturnFalse()
    {
        Guid customerId = Guid.NewGuid();

        _repositoryMock.Setup(r => 
                r.TryGetCustomer(customerId, It.IsAny<CancellationToken>())).ReturnsAsync((Customer?)null);
        
        bool result = await _service.Refund(customerId, 500m, CancellationToken.None);
        
        Assert.False(result);
    }
}