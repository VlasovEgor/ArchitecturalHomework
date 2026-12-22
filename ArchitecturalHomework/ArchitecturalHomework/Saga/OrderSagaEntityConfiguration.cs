namespace ArchitecturalHomework.Saga;

public sealed class OrderSagaConfiguration
{
    private readonly Dictionary<(OrderSagaState State, Type EventType), OrderSagaState> _transitions = new()
    {
        {
            (OrderSagaState.Created, typeof(OrderCreated)), 
            OrderSagaState.AwaitingReservation
        },
        {
            (OrderSagaState.AwaitingReservation, typeof(ReservationSucceeded)),
            OrderSagaState.AwaitingPayment
        },
        {
            (OrderSagaState.AwaitingReservation, typeof(ReservationFailed)),
            OrderSagaState.Failed
        },
        {
            (OrderSagaState.AwaitingPayment, typeof(PaymentSucceeded)),
            OrderSagaState.AwaitingShipping
        },
        {
            (OrderSagaState.AwaitingPayment, typeof(PaymentFailed)),
            OrderSagaState.AwaitingReservationRelease
        },
        {
            (OrderSagaState.AwaitingShipping, typeof(ShippingSucceeded)),
            OrderSagaState.Completed
        },
        {
            (OrderSagaState.AwaitingShipping, typeof(ShippingFailed)),
            OrderSagaState.AwaitingRefund
        },
        {
            (OrderSagaState.AwaitingReservationRelease, typeof(ReservationReleased)),
            OrderSagaState.Compensated
        },
        {
            (OrderSagaState.AwaitingReservationRelease, typeof(ReservationReleaseFailed)),
            OrderSagaState.CompensationFailed
        },
        {
            (OrderSagaState.AwaitingRefund, typeof(RefundSucceeded)),
            OrderSagaState.AwaitingReservationRelease
        },
        {
            (OrderSagaState.AwaitingRefund, typeof(RefundFailed)),
            OrderSagaState.CompensationFailed
        },
        {
            (OrderSagaState.AwaitingShipping, typeof(ShipmentPartiallyCreated)),
            OrderSagaState.AwaitingShipmentCancellation
        },
        {
            (OrderSagaState.AwaitingShipmentCancellation, typeof(ShipmentCancelled)),
            OrderSagaState.AwaitingRefund
        },
        {
            (OrderSagaState.AwaitingShipmentCancellation, typeof(ShipmentCancellationFailed)),
            OrderSagaState.CompensationFailed
        },
    };

    public OrderSagaState GetNextState(OrderSagaState currentState, IOrderSagaEvent sagaEvent)
    {
        (OrderSagaState currentState, Type) key = (currentState, sagaEvent.GetType());

        if (!_transitions.TryGetValue(key, out var nextState))
        {
            throw new InvalidOperationException(
                $"Transition from {currentState} " +
                $"by event {sagaEvent.GetType().Name} is not allowed.");
        }

        return nextState;
    }
}