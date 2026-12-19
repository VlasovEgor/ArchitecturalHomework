using ArchitecturalHomework.Models;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Repositories;

namespace ArchitecturalHomework.Services;

public class ReservationService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IInboxRepository _inboxRepository;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(IOrderRepository orderRepository, ILogger<ReservationService> logger,
        IInboxRepository inboxRepository)
    {
        _orderRepository = orderRepository;
        _logger = logger;
        _inboxRepository = inboxRepository;
    }

    public async Task<bool> Reservation(OutboxMessage message, CancellationToken token)
    {
        if (await _inboxRepository.HasMessage(message.Id, token))
            return true;

        Guid orderId = Guid.Parse(message.Payload);

        Order? order = await _orderRepository.TryGetOrder(orderId, token);
        if (order == null)
        {
            _logger.LogError($"Order {orderId} not found");
            return false;
        }

        _logger.LogInformation($"Order {orderId} found");

        foreach (OrderItem orderItem in order.OrderItems)
        {
            Product? product = await _orderRepository.TryGetProduct(orderItem.ProductId, token);
            if (product == null)
            {
                _logger.LogError($"Product {orderItem.ProductId} not found");
                return false;
            }

            if (product.Quantity < orderItem.Quantity)
            {
                _logger.LogError($"Product {orderItem.ProductId} is less than {orderItem.Quantity}");
                return false;
            }

            product.Quantity -= (uint)orderItem.Quantity;
        }

        await _inboxRepository.SetMessage(message.Id, token);
        return true;
    }
}