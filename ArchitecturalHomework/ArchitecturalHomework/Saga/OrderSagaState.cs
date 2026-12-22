namespace ArchitecturalHomework.Saga;

public enum OrderSagaState
{
    Created,
    AwaitingReservation,
    AwaitingPayment,
    AwaitingShipping,
    Completed,
    Failed,
    
    AwaitingReservationRelease,
    AwaitingRefund,
    Compensated,
    CompensationFailed,
    
    AwaitingShipmentCancellation
}