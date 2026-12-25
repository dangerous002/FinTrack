using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IAccountService
{
    /// <summary>Счета с остатками (правило 5). Архивные возвращаются только по запросу.</summary>
    Task<IReadOnlyList<AccountBalanceDto>> GetBalancesAsync(bool includeArchived, CancellationToken cancellationToken = default);

    Task<AccountBalanceDto> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateAccountRequest request, CancellationToken cancellationToken = default);

    /// <summary>Скрывает счёт, история сохраняется (правило 8).</summary>
    Task ArchiveAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Удаляет счёт. Если по нему есть история, бросает BusinessRuleException (правило 8).</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}