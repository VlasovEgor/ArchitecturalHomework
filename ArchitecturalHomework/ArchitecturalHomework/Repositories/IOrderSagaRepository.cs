using ArchitecturalHomework.Saga;

namespace ArchitecturalHomework.Repositories;

public interface IOrderSagaRepository
{
    Task<OrderSaga?> GetSaga(Guid orderId, CancellationToken token);

    void AddSaga(OrderSaga saga);

    Task SaveChanges(CancellationToken token);
}