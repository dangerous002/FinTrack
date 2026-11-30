using FinTrack.Application.Abstractions;
using FinTrack.Infrastructure.Repositories;

namespace FinTrack.Infrastructure.Persistence;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly FinTrackDbContext _context;

    public EfUnitOfWork(FinTrackDbContext context)
    {
        _context = context;
        Accounts = new AccountRepository(context);
        Categories = new CategoryRepository(context);
        Transactions = new TransactionRepository(context);
        Portfolios = new PortfolioRepository(context);
        Positions = new PositionRepository(context);
        Deals = new DealRepository(context);
        Goals = new GoalRepository(context);
        Assets = new AssetRepository(context);
    }

    public IAccountRepository Accounts { get; }
    public ICategoryRepository Categories { get; }
    public ITransactionRepository Transactions { get; }
    public IPortfolioRepository Portfolios { get; }
    public IPositionRepository Positions { get; }
    public IDealRepository Deals { get; }
    public IGoalRepository Goals { get; }
    public IAssetRepository Assets { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public void Dispose() => _context.Dispose();
}