namespace ArchitecturalHomework.Services;

public interface IShipmentService
{
    Task<ShipmentResult> Ship(Guid orderId, CancellationToken token);
    Task<bool> CancelShipment(Guid orderId, CancellationToken token);
}

public class ShipmentService: IShipmentService
{
    private readonly ILogger<ShipmentService> _logger;

    public ShipmentService(ILogger<ShipmentService> logger)
    {
        _logger = logger;
    }

    public async Task<ShipmentResult> Ship(Guid orderId, CancellationToken token)
    {
        await Task.Delay(1000, token);
        
        if (Random.Shared.Next(100) < 30)
            throw new TransientServiceException(
                "Shipment service is temporarily unavailable.");

        int random = Random.Shared.Next(100);
        
        return random switch
        {
            < 15 => ShipmentResult.Failed,
            < 30 => ShipmentResult.PartiallyCreated,
            _ => ShipmentResult.Success
        };
    }
    
    public async Task<bool> CancelShipment(Guid orderId, CancellationToken token)
    {
        await Task.Delay(500, token);

        _logger.LogInformation("Shipment for order {OrderId} cancelled", orderId);

        return true;
    }
}

public enum ShipmentResult
{
    Success,
    Failed,
    PartiallyCreated
}