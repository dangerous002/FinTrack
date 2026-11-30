using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface IPortfolioRepository : IRepository<Portfolio>
{
    Task<bool> HasHistoryAsync(int portfolioId, CancellationToken cancellationToken = default);
}