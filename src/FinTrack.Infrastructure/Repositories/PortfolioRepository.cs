using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class PortfolioRepository : EfRepository<Portfolio>, IPortfolioRepository
{
    public PortfolioRepository(FinTrackDbContext context) : base(context)
    {
    }

    public async Task<bool> HasHistoryAsync(int portfolioId, CancellationToken cancellationToken = default)
        => await Context.Positions.AnyAsync(p => p.PortfolioId == portfolioId, cancellationToken)
           || await Context.Goals.AnyAsync(g => g.PortfolioId == portfolioId, cancellationToken);
}