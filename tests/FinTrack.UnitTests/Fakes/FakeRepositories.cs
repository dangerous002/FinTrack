using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Entities;

namespace FinTrack.UnitTests.Fakes;

public class FakeAccountRepository : InMemoryRepository<Account>, IAccountRepository
{
    private readonly FakeData _data;

    public FakeAccountRepository(FakeData data) : base(data.Accounts)
    {
        _data = data;
    }

    public Task<bool> HasHistoryAsync(int accountId, CancellationToken cancellationToken = default)
        => Task.FromResult(
                    _data.Transactions.Any(t => t.AccountId == accountId || t.TargetAccountId == accountId)
                    || _data.Deals.Any(d => d.AccountId == accountId)
                    || _data.Goals.Any(g => g.AccountId == accountId)
                    || _data.Assets.Any(a => a.SaleAccountId == accountId));
}

public class FakeCategoryRepository : InMemoryRepository<Category>, ICategoryRepository
{
    private readonly FakeData _data;

    public FakeCategoryRepository(FakeData data) : base(data.Categories)
    {
        _data = data;
    }

    public Task<bool> HasHistoryAsync(int categoryId, CancellationToken cancellationToken = default)
        => Task.FromResult(
                _data.Transactions.Any(t => t.CategoryId == categoryId)
                || _data.Categories.Any(c => c.ParentId == categoryId));
}

public class FakeTransactionRepository : InMemoryRepository<Transaction>, ITransactionRepository
{
    public FakeTransactionRepository(FakeData data) : base(data.Transactions)
    {
    }

    public Task<IReadOnlyList<Transaction>> QueryAsync(TransactionFilter filter,CancellationToken cancellationToken = default)
    {
        IEnumerable<Transaction> query = Items;

        if (filter.From is { } from)
            query = query.Where(t => t.Date >= from);

        if (filter.To is { } to)
            query = query.Where(t => t.Date <= to);

        if (filter.AccountId is { } accountId)
            query = query.Where(t => t.AccountId == accountId || t.TargetAccountId == accountId);

        if (filter.CategoryId is { } categoryId)
            query = query.Where(t => t.CategoryId == categoryId);

        if (filter.Type is { } type)
            query = query.Where(t => t.Type == type);

        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            query = query.Where(t => t.Note is not null && t.Note.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        IReadOnlyList<Transaction> result = query
                                            .OrderByDescending(t => t.Date)
                                            .ThenByDescending(t => t.Id)
                                            .ToList();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<Transaction>> ListByAccountAsync(int accountId,CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Transaction>>( Items.Where(t => t.AccountId == accountId || t.TargetAccountId == accountId).ToList() );
}

public class FakePortfolioRepository : InMemoryRepository<Portfolio>, IPortfolioRepository
{
    private readonly FakeData _data;

    public FakePortfolioRepository(FakeData data) : base(data.Portfolios)
    {
        _data = data;
    }

    public Task<bool> HasHistoryAsync(int portfolioId, CancellationToken cancellationToken = default)
        => Task.FromResult(
                _data.Positions.Any(p => p.PortfolioId == portfolioId)
                || _data.Goals.Any(g => g.PortfolioId == portfolioId));
}

public class FakePositionRepository : InMemoryRepository<Position>, IPositionRepository
{
    private readonly FakeData _data;

    public FakePositionRepository(FakeData data) : base(data.Positions)
    {
        _data = data;
    }

    public Task<IReadOnlyList<Position>> ListByPortfolioAsync(int portfolioId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Position>>(Items.Where(p => p.PortfolioId == portfolioId).ToList());

    public Task<bool> HasHistoryAsync(int positionId, CancellationToken cancellationToken = default)
        => Task.FromResult(_data.Deals.Any(d => d.PositionId == positionId));
}

public class FakeDealRepository : InMemoryRepository<Deal>, IDealRepository
{
    public FakeDealRepository(FakeData data) : base(data.Deals)
    {
    }

    public Task<IReadOnlyList<Deal>> ListByPositionAsync(int positionId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Deal>>(
                Items.Where(d => d.PositionId == positionId).OrderBy(d => d.Date).ThenBy(d => d.Id).ToList());

    public Task<IReadOnlyList<Deal>> ListByAccountAsync(int accountId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Deal>>(Items.Where(d => d.AccountId == accountId).ToList());
}

public class FakeGoalRepository : InMemoryRepository<Goal>, IGoalRepository
{
    public FakeGoalRepository(FakeData data) : base(data.Goals)
    {
    }
}

public class FakeAssetRepository : InMemoryRepository<Asset>, IAssetRepository
{
    public FakeAssetRepository(FakeData data) : base(data.Assets)
    {
    }
}