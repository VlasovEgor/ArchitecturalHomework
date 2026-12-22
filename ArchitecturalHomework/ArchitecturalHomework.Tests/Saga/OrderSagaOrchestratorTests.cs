using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Saga;
using ArchitecturalHomework.Services;
using Moq;
using Polly;

namespace ArchitecturalHomework.Tests.Saga;

public class OrderSagaOrchestratorTests
{
    private readonly Mock<IReservationService> _reservationMock = new(MockBehavior.Strict);
    private readonly Mock<IPaymentService> _paymentMock = new(MockBehavior.Strict);
    private readonly Mock<IShipmentService> _shipmentMock = new(MockBehavior.Strict);
    private readonly Mock<IOrderSagaRepository> _repositoryMock = new();

    private readonly OrderSagaOrchestrator _orchestrator;
    private readonly OrderCreated _orderCreated;

    public OrderSagaOrchestratorTests()
    {
        _orderCreated = new OrderCreated(Guid.NewGuid(), Guid.NewGuid(), 1000m, "Card");

        _orchestrator = new OrderSagaOrchestrator(_reservationMock.Object, _paymentMock.Object, _shipmentMock.Object,
            new OrderSagaConfiguration(), _repositoryMock.Object, ResiliencePipeline.Empty);

        _repositoryMock.Setup(r => r.GetSaga(
                _orderCreated.OrderId, It.IsAny<CancellationToken>())).ReturnsAsync((OrderSaga?)null);
    }
    
    private void SetupReservation(bool success)
    {
        _reservationMock.Setup(r => r.Reservation(
                _orderCreated.OrderId, It.IsAny<CancellationToken>())).ReturnsAsync(success);
    }
    
    private void SetupPayment(PaymentError error = PaymentError.None)
    {
        _paymentMock.Setup(p => p.Pay(_orderCreated.CustomerId, _orderCreated.FinalPrice,
                _orderCreated.PaymentMethod, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentResult { ErrorCode = error });
    }
    
    private void SetupShipment(ShipmentResult result)
    {
        _shipmentMock.Setup(s => s.Ship(_orderCreated.OrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }
    
    private void SetupRefund(bool success)
    {
        _paymentMock.Setup(p => p.Refund(_orderCreated.CustomerId, _orderCreated.FinalPrice, 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(success);
    }
    
    private void SetupReleaseReservation(bool success)
    {
        _reservationMock.Setup(r => r.ReleaseReservation(_orderCreated.OrderId, 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(success);
    }
    
    [Fact]
    public async Task StartAsync_WhenAllStepsSuccessful_ShouldCompleteSaga()
    {
        SetupReservation(true);
        SetupPayment();
        SetupShipment(ShipmentResult.Success);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Completed, saga.State);

        _repositoryMock.Verify(r => r.AddSaga(It.IsAny<OrderSaga>()), Times.Once());

        _reservationMock.Verify(r => r.Reservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _paymentMock.Verify(p => p.Pay(_orderCreated.CustomerId, _orderCreated.FinalPrice, 
                _orderCreated.PaymentMethod, It.IsAny<CancellationToken>()),
            Times.Once());

        _shipmentMock.Verify(s => s.Ship(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.VerifyNoOtherCalls();
        _paymentMock.VerifyNoOtherCalls();
        _shipmentMock.VerifyNoOtherCalls();
    }
    
    
    [Fact]
    public async Task StartAsync_WhenReservationFails_ShouldFailSaga()
    {
        SetupReservation(false);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Failed, saga.State);

        _reservationMock.Verify(r => r.Reservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.VerifyNoOtherCalls();
        _paymentMock.VerifyNoOtherCalls();
        _shipmentMock.VerifyNoOtherCalls();
    }
    
    [Fact]
    public async Task StartAsync_WhenPaymentFails_ShouldReleaseReservation()
    {
        SetupReservation(true);
        SetupPayment(PaymentError.ProviderDeclined);
        SetupReleaseReservation(true);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Compensated, saga.State);

        _reservationMock.Verify(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _paymentMock.Verify(p => p.Refund(It.IsAny<Guid>(), It.IsAny<decimal>(),
                It.IsAny<CancellationToken>()),
            Times.Never());

        _shipmentMock.VerifyNoOtherCalls();
    }
    
    [Fact]
    public async Task StartAsync_WhenShippingFails_ShouldRefundAndReleaseReservation()
    {
        SetupReservation(true);
        SetupPayment();
        SetupShipment(ShipmentResult.Failed);
        SetupRefund(true);
        SetupReleaseReservation(true);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Compensated, saga.State);

        _paymentMock.Verify(p => p.Refund(_orderCreated.CustomerId, 
                _orderCreated.FinalPrice, It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.Verify(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _shipmentMock.Verify(s => s.CancelShipment(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }
    
    [Fact]
    public async Task StartAsync_WhenShipmentPartiallyCreated_ShouldCompensateInReverseOrder()
    {
        SetupReservation(true);
        SetupPayment();
        SetupShipment(ShipmentResult.PartiallyCreated);

        MockSequence sequence = new MockSequence();

        _shipmentMock.InSequence(sequence)
            .Setup(s => s.CancelShipment(_orderCreated.OrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _paymentMock.InSequence(sequence)
            .Setup(p => p.Refund(_orderCreated.CustomerId, _orderCreated.FinalPrice, 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _reservationMock.InSequence(sequence)
            .Setup(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Compensated, saga.State);

        _shipmentMock.Verify(s => s.CancelShipment(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _paymentMock.Verify(p => p.Refund(_orderCreated.CustomerId, _orderCreated.FinalPrice, 
                It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.Verify(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());
    }
    
    [Fact]
    public async Task StartAsync_WhenRefundFails_ShouldReturnCompensationFailed()
    {
        SetupReservation(true);
        SetupPayment();
        SetupShipment(ShipmentResult.Failed);
        SetupRefund(false);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.CompensationFailed, saga.State);

        _paymentMock.Verify(p => p.Refund(_orderCreated.CustomerId, _orderCreated.FinalPrice,
                It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.Verify(r => r.ReleaseReservation(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never());
    }
    
    
    [Fact]
    public async Task StartAsync_WhenReleaseReservationFails_ShouldReturnCompensationFailed()
    {
        SetupReservation(true);
        SetupPayment(PaymentError.ProviderDeclined);
        SetupReleaseReservation(false);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.CompensationFailed, saga.State);

        _reservationMock.Verify(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());
    }
    
    [Fact]
    public async Task StartAsync_WhenSagaRestored_ShouldContinueFromSavedState()
    {
        OrderSaga existingSaga = new OrderSaga(_orderCreated);

        existingSaga.ChangeState(OrderSagaState.AwaitingReservationRelease);

        _repositoryMock.Setup(r => r.GetSaga(_orderCreated.OrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSaga);

        SetupReleaseReservation(true);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Compensated, saga.State);

        _repositoryMock.Verify(r => r.AddSaga(It.IsAny<OrderSaga>()), Times.Never());

        _reservationMock.Verify(r => r.ReleaseReservation(_orderCreated.OrderId, It.IsAny<CancellationToken>()),
            Times.Once());

        _reservationMock.VerifyNoOtherCalls();
        _paymentMock.VerifyNoOtherCalls();
        _shipmentMock.VerifyNoOtherCalls();
    }
    
    [Fact]
    public async Task StartAsync_WhenSagaAlreadyCompleted_ShouldNotExecuteAnySteps()
    {
        var existingSaga = new OrderSaga(_orderCreated);

        existingSaga.ChangeState(OrderSagaState.Completed);

        _repositoryMock.Setup(r => r.GetSaga(_orderCreated.OrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSaga);
        
        OrderSaga saga = await _orchestrator.StartAsync(_orderCreated, CancellationToken.None);
        
        Assert.Equal(OrderSagaState.Completed, saga.State);

        _repositoryMock.Verify(r => r.AddSaga(It.IsAny<OrderSaga>()), Times.Never());

        _repositoryMock.Verify(r => r.SaveChanges(It.IsAny<CancellationToken>()), Times.Never());

        _reservationMock.VerifyNoOtherCalls();
        _paymentMock.VerifyNoOtherCalls();
        _shipmentMock.VerifyNoOtherCalls();
    }
    
}