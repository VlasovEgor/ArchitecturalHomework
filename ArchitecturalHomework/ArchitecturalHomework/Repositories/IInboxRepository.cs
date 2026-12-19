using ArchitecturalHomework.Models;

namespace ArchitecturalHomework.Repositories;

public interface IInboxRepository
{
    Task<bool> HasMessage(Guid messageId, CancellationToken cancellationToken);
    Task SetMessage(Guid messageId, CancellationToken cancellationToken);
}