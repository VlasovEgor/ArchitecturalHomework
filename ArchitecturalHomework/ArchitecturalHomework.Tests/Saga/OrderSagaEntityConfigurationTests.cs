using ArchitecturalHomework.Saga;

namespace ArchitecturalHomework.Tests.Saga;

public class OrderSagaConfigurationTests
{
    public static IEnumerable<object[]> ValidTransitions()
    {
        Guid orderId = Guid.NewGuid();

        yield return new object[]
        {
            OrderSagaState.AwaitingReservation,
            new ReservationSucceeded(orderId),
            OrderSagaState.AwaitingPayment
        };

        yield return new object[]
        {
            OrderSagaState.AwaitingPayment,
            new PaymentFailed(orderId),
            OrderSagaState.AwaitingReservationRelease
        };
    }
    
    private readonly OrderSagaConfiguration _configuration = new();
    
    [Theory]
    [MemberData(nameof(ValidTransitions))]
    public void GetNextState_WhenTransitionValid_ShouldReturnExpectedState(OrderSagaState currentState, 
        IOrderSagaEvent sagaEvent, OrderSagaState expectedState)
    {
        OrderSagaState result = _configuration.GetNextState(currentState, sagaEvent);

        Assert.Equal(expectedState, result);
    }
    
    [Fact]
    public void GetNextState_WhenTransitionInvalid_ShouldThrowException()
    {
        OrderSagaState state = OrderSagaState.AwaitingReservation;
        PaymentSucceeded sagaEvent = new PaymentSucceeded(Guid.NewGuid());
        
        Assert.Throws<InvalidOperationException>(() => _configuration.GetNextState(state, sagaEvent));
    }
}