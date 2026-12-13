using FinTrack.Application.Dto;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public interface INetWorthService
{
    /// <summary>
    /// Чистый капитал на конец периода (для текущего периода — на <paramref name="today"/>)
    /// и изменение к концу прошлого периода. В первой версии — только остатки активных счетов.
    /// </summary>
    Task<NetWorthDto> GetNetWorthAsync(Period period, DateOnly today, CancellationToken cancellationToken = default);
}