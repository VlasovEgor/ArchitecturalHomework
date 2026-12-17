using ArchitecturalHomework.DTO;

namespace ArchitecturalHomework;

public interface IIdempotencyStore
{
    bool HasIdempotencyKey(string idempotencyKey);
    bool TryGetValueIdempotencyKey(string idempotencyKey, out OrderDto orderId);
    void SetIdempotencyKey(string idempotencyKey, OrderDto orderId);
}