using FinTrack.Application.Dto;
using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface ITransactionRepository : IRepository<Transaction>
{
    Task<IReadOnlyList<Transaction>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Все операции счёта, где он источник или получатель (для расчёта остатка).</summary>
    Task<IReadOnlyList<Transaction>> ListByAccountAsync(int accountId, CancellationToken cancellationToken = default);
}