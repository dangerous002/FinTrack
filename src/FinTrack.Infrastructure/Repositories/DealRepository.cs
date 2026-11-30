using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class DealRepository : EfRepository<Deal>, IDealRepository
{
    public DealRepository(FinTrackDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Deal>> ListByPositionAsync(int positionId,CancellationToken cancellationToken = default)
        => await Context.Deals
                .AsNoTracking()
                .Where(d => d.PositionId == positionId)
                .OrderBy(d => d.Date)
                .ThenBy(d => d.Id)
                .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Deal>> ListByAccountAsync(int accountId, CancellationToken cancellationToken = default)
        => await Context.Deals
                .AsNoTracking()
                .Where(d => d.AccountId == accountId)
                .ToListAsync(cancellationToken);
}