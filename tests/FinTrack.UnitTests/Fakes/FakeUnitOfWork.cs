using FinTrack.Application.Abstractions;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly FakeUnitOfWorkFactory _factory;
    private readonly FakeData _working;

    internal FakeUnitOfWork(FakeUnitOfWorkFactory factory, FakeData working)
    {
        _factory = factory;
        _working = working;

        Accounts = new FakeAccountRepository(working);
        Categories = new FakeCategoryRepository(working);
        Transactions = new FakeTransactionRepository(working);
        Portfolios = new FakePortfolioRepository(working);
        Positions = new FakePositionRepository(working);
        Deals = new FakeDealRepository(working);
        Goals = new FakeGoalRepository(working);
        Assets = new FakeAssetRepository(working);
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
    {
        if (_factory.FailOnSave)
            throw new InvalidOperationException("Имитация сбоя при сохранении.");

        _factory.Commit(_working);
        return Task.FromResult(1);
    }

    public void Dispose()
    {
    }
}