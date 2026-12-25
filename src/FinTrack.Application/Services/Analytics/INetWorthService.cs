using FinTrack.Application.Dto;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public interface INetWorthService
{
    /// <summary>
    /// Чистый капитал на конец периода (для текущего периода — на <paramref name="today"/>)
    /// и изменение к концу прошлого периода (правило 12: остатки активных счетов плюс стоимость портфелей и имущества)
    /// </summary>
    Task<NetWorthDto> GetNetWorthAsync(Period period, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>
    /// Чистый капитал по месяцам для линейного графика. Окно как у столбцов доходов и расходов:
    /// для года 12 месяцев, для остальных видов 6, последний месяц — тот, на который приходится конец периода.
    /// Месяцы по возрастанию; месяцы после «сегодня» не включаются.
    /// </summary>
    Task<IReadOnlyList<NetWorthPointDto>> GetHistoryAsync(Period period, DateOnly today, CancellationToken cancellationToken = default);
}