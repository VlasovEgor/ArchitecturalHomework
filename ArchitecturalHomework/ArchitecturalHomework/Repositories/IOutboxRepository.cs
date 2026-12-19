using ArchitecturalHomework.Outbox;

namespace ArchitecturalHomework.Repositories;

public interface IOutboxRepository
{
    Task<List<OutboxMessage>> GetUnprocessedOutboxMessages(CancellationToken cancellationToken);
    Task MarkOutboxMessageAsProcessed(OutboxMessage message, CancellationToken cancellationToken);
}