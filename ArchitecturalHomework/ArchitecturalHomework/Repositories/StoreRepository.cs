using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Saga;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ArchitecturalHomework.Repositories;

public class StoreRepository: IOrderRepository, IOutboxRepository, IInboxRepository, IOrderSagaRepository
{   
    private readonly StoreDbContext _storeDbContext;
    
    public StoreRepository(StoreDbContext context)
    {
        _storeDbContext = context;
    }
    
    public async Task<List<Order>> GetOrders(CancellationToken cancellationToken)
    {
        var result = await _storeDbContext.Orders.ToListAsync(cancellationToken);
        return result;
    }
    
    public async Task<List<Order>> GetOrdersByCustomerId(Guid customerId,CancellationToken cancellationToken)
    {
        var result = await _storeDbContext.Orders.Where(o => o.CustomerId == customerId).ToListAsync(cancellationToken);
        return result;
    }

    public async Task<Customer?> TryGetCustomer(Guid customerId, CancellationToken cancellationToken)
    {
        var result = await _storeDbContext.Customers.FirstOrDefaultAsync(c => c.CustomerId == customerId, 
            cancellationToken);
        return result;
    }

    public async Task<Product?> TryGetProduct(Guid productId, CancellationToken cancellationToken)
    {
        var result = await _storeDbContext.Products.FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);
        return result;
    }

    public async Task<bool> HasProduct(Guid productId, CancellationToken cancellationToken)
    {
        var result = await _storeDbContext.Products.AnyAsync(p => p.ProductId == productId, cancellationToken);
        return result;
    }

    public async Task CreateOrder(Order order, OutboxMessage message, CancellationToken cancellationToken)
    {
        await _storeDbContext.Orders.AddAsync(order, cancellationToken);
        await _storeDbContext.OrderItems.AddRangeAsync(order.OrderItems, cancellationToken);
        await _storeDbContext.OutboxMessages.AddAsync(message, cancellationToken);
        await _storeDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Order?> TryGetOrder(Guid orderId, CancellationToken cancellationToken)
    {
         return  await _storeDbContext.Orders.Include(order => order.OrderItems)
            .ThenInclude(orderItem => orderItem.Product)
            .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);
    }

    public async Task<OrderSaga?> GetSaga(Guid orderId, CancellationToken token)
    {
        return await _storeDbContext.OrderSagas.FirstOrDefaultAsync(s => s.OrderId == orderId, token);
    }

    public void AddSaga(OrderSaga saga)
    {
        _storeDbContext.OrderSagas.Add(saga);
    }

    public async Task SaveChanges(CancellationToken cancellationToken)
    {
        await _storeDbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Product>> GetProductsByIds(Guid[] productIds, CancellationToken token)
    {
        return await _storeDbContext.Products.Where(p => productIds.Contains(p.ProductId)).ToListAsync(token);
    }

    public async Task<List<OutboxMessage>> GetUnprocessedOutboxMessages(CancellationToken cancellationToken)
    {
        return await _storeDbContext.OutboxMessages.Where(o => o.ProcessedOn == null).ToListAsync(cancellationToken);
    }

    public async Task MarkOutboxMessageAsProcessed(OutboxMessage message, CancellationToken cancellationToken)
    { 
        message.ProcessedOn = DateTimeOffset.UtcNow;
        await _storeDbContext.SaveChangesAsync(cancellationToken);
       
    }

    public async Task<bool> HasMessage(Guid messageId, CancellationToken cancellationToken)
    {
        return await _storeDbContext.InboxMessages.AnyAsync(m => m.Id == messageId, cancellationToken);
    }

    public async Task SetMessage(Guid messageId, CancellationToken cancellationToken)
    {
        await _storeDbContext.InboxMessages.AddAsync(new InboxMessage() { Id = messageId, }, cancellationToken);
        try
        {
            await _storeDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_InboxMessages" })
        {
        }
    }
}
