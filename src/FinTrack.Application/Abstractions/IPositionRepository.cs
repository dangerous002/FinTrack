using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface IPositionRepository : IRepository<Position>
{
    Task<IReadOnlyList<Position>> ListByPortfolioAsync(int portfolioId, CancellationToken cancellationToken = default);
    Task<bool> HasHistoryAsync(int positionId, CancellationToken cancellationToken = default);
}