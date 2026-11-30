using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class PositionRepository : EfRepository<Position>, IPositionRepository
{
    public PositionRepository(FinTrackDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Position>> ListByPortfolioAsync(int portfolioId, CancellationToken cancellationToken = default)
        => await Context.Positions
                .AsNoTracking()
                .Where(p => p.PortfolioId == portfolioId)
                .ToListAsync(cancellationToken);

    public async Task<bool> HasHistoryAsync(int positionId, CancellationToken cancellationToken = default)
        => await Context.Deals.AnyAsync(d => d.PositionId == positionId, cancellationToken);
}