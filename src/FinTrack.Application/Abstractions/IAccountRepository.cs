using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface IAccountRepository : IRepository<Account>
{
    /// <summary>Есть ли по счёту операции или сделки (правило 8: такой счёт только архивируется).</summary>
    Task<bool> HasHistoryAsync(int accountId, CancellationToken cancellationToken = default);
}