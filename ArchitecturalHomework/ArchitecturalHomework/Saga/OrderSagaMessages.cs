namespace ArchitecturalHomework.Saga;

public interface IOrderSagaEvent { Guid OrderId { get; } }

public record OrderCreated(Guid OrderId, Guid CustomerId, decimal FinalPrice, string PaymentMethod ) : IOrderSagaEvent;

public record ReservationSucceeded(Guid OrderId) : IOrderSagaEvent;
public record ReservationFailed(Guid OrderId) : IOrderSagaEvent;

public record ReservationReleased(Guid OrderId) : IOrderSagaEvent;
public record ReservationReleaseFailed(Guid OrderId) : IOrderSagaEvent;

public record PaymentSucceeded(Guid OrderId) : IOrderSagaEvent;
public record PaymentFailed(Guid OrderId) : IOrderSagaEvent;

public record RefundSucceeded(Guid OrderId) : IOrderSagaEvent;
public record RefundFailed(Guid OrderId) : IOrderSagaEvent;

public record ShippingSucceeded(Guid OrderId) : IOrderSagaEvent;
public record ShippingFailed(Guid OrderId) : IOrderSagaEvent;

public record ShipmentPartiallyCreated(Guid OrderId) : IOrderSagaEvent;
public record ShipmentCancelled(Guid OrderId) : IOrderSagaEvent;
public record ShipmentCancellationFailed(Guid OrderId) : IOrderSagaEvent;

