using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class TransactionRepository : EfRepository<Transaction>, ITransactionRepository
{
    public TransactionRepository(FinTrackDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Transaction>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default)
    {
        var query = Context.Transactions
            .AsNoTracking()
            .Include(t => t.Account)
            .Include(t => t.TargetAccount)
            .Include(t => t.Category)
            .AsQueryable();

        if (filter.From is { } from)
        {
            query = query.Where(t => t.Date >= from);
        }

        if (filter.To is { } to)
        {
            query = query.Where(t => t.Date <= to);
        }

        if (filter.AccountId is { } accountId)
        {
            query = query.Where(t => t.AccountId == accountId || t.TargetAccountId == accountId);
        }

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(t => t.CategoryId == categoryId);
        }

        if (filter.Type is { } type)
        {
            query = query.Where(t => t.Type == type);
        }

        var items = await query
                    .OrderByDescending(t => t.Date)
                    .ThenByDescending(t => t.Id)
                    .ToListAsync(cancellationToken);

        // Поиск по тексту выполняется в памяти: LIKE в SQLite не различает регистр только для латиницы,
        // а комментарии в основном на русском.
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            items = items
                    .Where(t => t.Note is not null && t.Note.Contains(text, StringComparison.OrdinalIgnoreCase))
                    .ToList();
        }

        return items;
    }

    public async Task<IReadOnlyList<Transaction>> ListByAccountAsync(
        int accountId,
        CancellationToken cancellationToken = default)
        => await Context.Transactions
                .AsNoTracking()
                .Where(t => t.AccountId == accountId || t.TargetAccountId == accountId)
                .ToListAsync(cancellationToken);
}