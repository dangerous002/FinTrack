using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface IDealRepository : IRepository<Deal>
{
    Task<IReadOnlyList<Deal>> ListByPositionAsync(int positionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Deal>> ListByAccountAsync(int accountId,CancellationToken cancellationToken = default);
}