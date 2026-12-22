using ArchitecturalHomework.Models;
using ArchitecturalHomework.Repositories;

namespace ArchitecturalHomework.Services;

public interface IReservationService
{
    Task<bool> Reservation(Guid orderId, CancellationToken token);
    Task<bool> ReleaseReservation(Guid orderId, CancellationToken token);
}

public class ReservationService: IReservationService
{   
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(IOrderRepository orderRepository, ILogger<ReservationService> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task<bool> Reservation(Guid orderId, CancellationToken token)
    {
        Order? order = await _orderRepository.TryGetOrder(orderId, token);
        if (order == null)
        {
            _logger.LogError($"Order {orderId} not found");
            return false;
        }

        _logger.LogInformation($"Order {orderId} found");

        foreach (OrderItem orderItem in order.OrderItems)
        {
            Product? product = orderItem.Product;

            if (product.Quantity < orderItem.Quantity)
            {
                _logger.LogError($"Product {orderItem.ProductId} is less than {orderItem.Quantity}");
                return false;
            }
        }
        
        foreach (OrderItem orderItem in order.OrderItems)
        {
            orderItem.Product.Quantity -= (uint)orderItem.Quantity;
        }
        
        return true;
    }
    
    public async Task<bool> ReleaseReservation(Guid orderId, CancellationToken token)
    {
        Order? order = await _orderRepository.TryGetOrder(orderId, token);

        if (order == null)
        {
            _logger.LogError("Order {OrderId} not found", orderId);
            return false;
        }

        foreach (OrderItem orderItem in order.OrderItems)
        {
            orderItem.Product.Quantity += (uint)orderItem.Quantity;
        }

        return true;
    }
}