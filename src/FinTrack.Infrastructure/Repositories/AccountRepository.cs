using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class AccountRepository : EfRepository<Account>, IAccountRepository
{
    public AccountRepository(FinTrackDbContext context)
        : base(context)
    {
    }

    public async Task<bool> HasHistoryAsync(int accountId, CancellationToken cancellationToken = default)
        => await Context.Transactions.AnyAsync(
               t => t.AccountId == accountId || t.TargetAccountId == accountId, cancellationToken)
                    || await Context.Deals.AnyAsync(d => d.AccountId == accountId, cancellationToken)
                    || await Context.Goals.AnyAsync(g => g.AccountId == accountId, cancellationToken)
                    || await Context.Assets.AnyAsync(a => a.SaleAccountId == accountId, cancellationToken);
}