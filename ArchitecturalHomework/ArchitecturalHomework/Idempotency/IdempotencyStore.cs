using ArchitecturalHomework.DTO;

namespace ArchitecturalHomework;

public class IdempotencyStore: IIdempotencyStore
{   
    private readonly Dictionary<string, OrderDto> _idempotencyKeys = new Dictionary<string, OrderDto>();
    
    public bool HasIdempotencyKey(string idempotencyKey)
    {
        return _idempotencyKeys.ContainsKey(idempotencyKey);
    }

    public bool TryGetValueIdempotencyKey(string idempotencyKey, out OrderDto order)
    {   
        return  _idempotencyKeys.TryGetValue(idempotencyKey, out order);
    }

    public void SetIdempotencyKey(string idempotencyKey, OrderDto order)
    {
        _idempotencyKeys[idempotencyKey] = order;
    }
}