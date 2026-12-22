using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Services;
using Polly;

namespace ArchitecturalHomework.Saga;

public sealed class OrderSagaOrchestrator
{
    private readonly IReservationService _reservationService;
    private readonly IPaymentService _paymentService;
    private readonly IShipmentService _shipmentService;
    private readonly OrderSagaConfiguration _entityConfiguration;
    private readonly IOrderSagaRepository _sagaRepository;
    private readonly ResiliencePipeline _retryPipeline;
    
    private readonly Dictionary<OrderSagaState, Func<OrderSaga, CancellationToken, Task<IOrderSagaEvent>>> _entryActions;

    public OrderSagaOrchestrator(IReservationService reservationService, IPaymentService paymentService,
        IShipmentService shipmentService, OrderSagaConfiguration entityConfiguration, IOrderSagaRepository sagaRepository, ResiliencePipeline retryPipeline)
    {
        _reservationService = reservationService;
        _paymentService = paymentService;
        _shipmentService = shipmentService;
        _entityConfiguration = entityConfiguration;
        _sagaRepository = sagaRepository;
        _retryPipeline = retryPipeline;

        _entryActions = new()
        {
            { OrderSagaState.AwaitingReservation, Reserve },
            { OrderSagaState.AwaitingPayment, Pay },
            { OrderSagaState.AwaitingShipping, Ship },
            { OrderSagaState.AwaitingReservationRelease, ReleaseReservation },
            { OrderSagaState.AwaitingRefund, RefundAsync },
            { OrderSagaState.AwaitingShipmentCancellation, CancelShipment }
        };
    }

    public async Task<OrderSaga> StartAsync(OrderCreated orderCreated, CancellationToken token)
    {
        OrderSaga? saga = await _sagaRepository.GetSaga(orderCreated.OrderId, token);

        if (saga == null)
        {
            saga = new OrderSaga(orderCreated);
            _sagaRepository.AddSaga(saga);
        }
        
        if (saga.State == OrderSagaState.Created)
        {
            OrderSagaState nextState = _entityConfiguration.GetNextState(saga.State, orderCreated);

            saga.ChangeState(nextState);

            await _sagaRepository.SaveChanges(token);
        }
        
        while (saga.State is not (OrderSagaState.Completed or OrderSagaState.Failed or
                      OrderSagaState.Compensated or OrderSagaState.CompensationFailed))
        {
            token.ThrowIfCancellationRequested();
            
            IOrderSagaEvent sagaEvent = await OnEntry(saga, token);

            OrderSagaState nextState = _entityConfiguration.GetNextState(saga.State, sagaEvent);

            saga.ChangeState(nextState);

            await _sagaRepository.SaveChanges(token);
        }
        
        return saga;
    }
    
    private Task<IOrderSagaEvent> OnEntry(OrderSaga saga, CancellationToken token)
    {
        if (!_entryActions.TryGetValue(saga.State, out var action))
        {
            throw new InvalidOperationException($"Entry action for {saga.State} is not registered.");
        }

        return action(saga, token);
    }
    
    private async Task<IOrderSagaEvent> Reserve(OrderSaga saga, CancellationToken token)
    {
        bool success = await _reservationService.Reservation(saga.OrderId, token);

        return success ? new ReservationSucceeded(saga.OrderId) : new ReservationFailed(saga.OrderId);
    }

    private async Task<IOrderSagaEvent> Pay(OrderSaga saga, CancellationToken token)
    {   
        try
        {
            PaymentResult result = await _retryPipeline.ExecuteAsync(
                async ct => await _paymentService.Pay(saga.CustomerId, saga.FinalPrice, saga.PaymentMethod, ct),
                token);

            return result.IsSuccessful ? new PaymentSucceeded(saga.OrderId) : new PaymentFailed(saga.OrderId);
        }
        catch (TransientServiceException)
        {
            return new PaymentFailed(saga.OrderId);
        }
    }

    private async Task<IOrderSagaEvent> Ship(OrderSaga saga, CancellationToken token)
    {
        try
        {
            ShipmentResult result = await _retryPipeline.ExecuteAsync(async ct => 
                await _shipmentService.Ship(saga.OrderId, ct),
                token);
            
            if (result == ShipmentResult.PartiallyCreated)
                return new ShipmentPartiallyCreated(saga.OrderId);
            
            return result == ShipmentResult.Success ? 
                new ShippingSucceeded(saga.OrderId) : 
                new ShippingFailed(saga.OrderId);
        }
        catch (TransientServiceException)
        {
            return new ShippingFailed(saga.OrderId);
        }
    }
    
    private async Task<IOrderSagaEvent> ReleaseReservation(OrderSaga saga, CancellationToken token)
    {
        bool success = await _reservationService.ReleaseReservation(saga.OrderId, token);

        return success ? new ReservationReleased(saga.OrderId) : new ReservationReleaseFailed(saga.OrderId);
    }
    
    private async Task<IOrderSagaEvent> RefundAsync(OrderSaga saga, CancellationToken token)
    {
        bool success = await _paymentService.Refund(saga.CustomerId, saga.FinalPrice, token);

        return success ? new RefundSucceeded(saga.OrderId) : new RefundFailed(saga.OrderId);
    }
    
    private async Task<IOrderSagaEvent> CancelShipment(OrderSaga saga, CancellationToken token)
    {
        bool success = await _shipmentService.CancelShipment(saga.OrderId, token);

        return success ? new ShipmentCancelled(saga.OrderId) : new ShipmentCancellationFailed(saga.OrderId);
    }
}