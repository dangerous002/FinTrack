namespace FinTrack.Application.Abstractions;

/// <summary>Одна операция с данными. Все изменения сохраняются вместе в одной транзакции.</summary>
public interface IUnitOfWork : IDisposable
{
    IAccountRepository Accounts { get; }
    ICategoryRepository Categories { get; }
    ITransactionRepository Transactions { get; }
    IPortfolioRepository Portfolios { get; }
    IPositionRepository Positions { get; }
    IDealRepository Deals { get; }
    IGoalRepository Goals { get; }
    IAssetRepository Assets { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}