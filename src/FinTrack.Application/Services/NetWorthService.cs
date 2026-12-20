using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class NetWorthService(IUnitOfWorkFactory unitOfWorkFactory) : INetWorthService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;

    public async Task<NetWorthDto> GetNetWorthAsync(Period period, DateOnly today, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = _unitOfWorkFactory.Create();

        var accounts = (await unitOfWork.Accounts.ListAsync(cancellationToken)).Where(a => !a.IsArchived).ToList();
        var transactions = await unitOfWork.Transactions.ListAsync(cancellationToken);
        var deals = await unitOfWork.Deals.ListAsync(cancellationToken);

        // Не дальше «сегодня»: для текущего периода конец ещё в будущем.
        var currentDate = Min(period.End, today);
        var previousDate = Min(period.Previous().End, today);

        var value = accounts.Sum(a => BalanceCalculator.Calculate(a, transactions, deals, currentDate));
        var previousValue = accounts.Sum(a => BalanceCalculator.Calculate(a, transactions, deals, previousDate));

        return new NetWorthDto(value, value - previousValue, TrendCalculator.PercentChange(previousValue, value));
    }

    public Task<IReadOnlyList<NetWorthPointDto>> GetHistoryAsync(Period period, DateOnly today, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    private static DateOnly Min(DateOnly a, DateOnly b) => a <= b ? a : b;
}