using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;

namespace ArchitecturalHomework.Repositories;

public interface IOrderRepository
{
     Task<List<Order>> GetOrders(CancellationToken cancellationToken);
     Task<List<Order>> GetOrdersByCustomerId(Guid customerId, CancellationToken cancellationToken);
     Task<Customer?> TryGetCustomer(Guid customerId, CancellationToken cancellationToken);
     Task<Product?> TryGetProduct(Guid productId, CancellationToken cancellationToken);
     Task<bool> HasProduct(Guid productId, CancellationToken cancellationToken);
     Task CreateOrder(Order order, OutboxMessage message, CancellationToken cancellationToken);
     Task<Order?> TryGetOrder(Guid orderId, CancellationToken cancellationToken);
     Task SaveChanges(CancellationToken cancellationToken);
     Task<List<Product>> GetProductsByIds(Guid[] productIds, CancellationToken token);

}