using System.ComponentModel.DataAnnotations.Schema;

namespace ArchitecturalHomework.Saga;

public sealed class OrderSaga
{
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal FinalPrice { get; private set; }
    public string PaymentMethod { get; private set; } = null!;

    public OrderSagaState State { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    
    
    [NotMapped]
    public OrderStatus OrderStatus => State switch
    {
        OrderSagaState.Created => OrderStatus.Pending,
        OrderSagaState.AwaitingReservation => OrderStatus.Pending,
        OrderSagaState.AwaitingPayment => OrderStatus.Reserved,
        OrderSagaState.AwaitingShipping => OrderStatus.Paid,
        OrderSagaState.Completed => OrderStatus.Shipped,
        OrderSagaState.Failed => OrderStatus.Failed,
        OrderSagaState.AwaitingRefund => OrderStatus.Failed,
        OrderSagaState.AwaitingReservationRelease => OrderStatus.Failed,
        OrderSagaState.CompensationFailed => OrderStatus.Failed,
        OrderSagaState.AwaitingShipmentCancellation => OrderStatus.Failed,
        OrderSagaState.Compensated => OrderStatus.Compensated,

        _ => throw new ArgumentOutOfRangeException()
    };
    
    private OrderSaga()
    {
    }
    
    public OrderSaga(OrderCreated orderCreated)
    {
        OrderId = orderCreated.OrderId;
        CustomerId = orderCreated.CustomerId;
        FinalPrice = orderCreated.FinalPrice;
        PaymentMethod = orderCreated.PaymentMethod;
        
        State = OrderSagaState.Created;
        
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void ChangeState(OrderSagaState nextState)
    {
        State = nextState;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}