using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class NetWorthService(IUnitOfWorkFactory unitOfWorkFactory) : INetWorthService
{
    private const int MonthsForShortPeriod = 6;
    private const int MonthsForYear = 12;

    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;

    public async Task<NetWorthDto> GetNetWorthAsync(Period period, DateOnly today, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = _unitOfWorkFactory.Create();
        var data = await LoadAsync(unitOfWork, cancellationToken);

        // Не дальше «сегодня»: для текущего периода конец ещё в будущем.
        var current = data.ValueAt(Min(period.End, today));
        var previous = data.ValueAt(Min(period.Previous().End, today));

        return new NetWorthDto(
            current.Total,
            current.Total - previous.Total,
            TrendCalculator.PercentChange(previous.Total, current.Total),
            current.Accounts,
            current.Portfolios,
            current.Assets);
    }

    public async Task<IReadOnlyList<NetWorthPointDto>> GetHistoryAsync(
        Period period,
        DateOnly today,
        CancellationToken cancellationToken = default)
    {
        // Окно месяцев то же, что у столбцов «Доходы и расходы» (AnalyticsService).
        var count = period.Kind == PeriodKind.Year ? MonthsForYear : MonthsForShortPeriod;
        var last = Period.Containing(PeriodKind.Month, period.End);
        var first = last.Shift(-(count - 1));

        using var unitOfWork = _unitOfWorkFactory.Create();
        var data = await LoadAsync(unitOfWork, cancellationToken);

        var points = new List<NetWorthPointDto>(count);
        for (var i = 0; i < count; i++)
        {
            var month = first.Shift(i);

            // Будущие месяцы не рисуем: иначе линия растянула бы сегодняшнее значение вперёд.
            if (month.Start > today)
                break;

            points.Add(new NetWorthPointDto(month.Start, data.ValueAt(Min(month.End, today)).Total));
        }

        return points;
    }

    private static async Task<Snapshot> LoadAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var accounts = (await unitOfWork.Accounts.ListAsync(cancellationToken)).Where(a => !a.IsArchived).ToList();
        var transactions = (await unitOfWork.Transactions.ListAsync(cancellationToken)).ToList();
        var deals = (await unitOfWork.Deals.ListAsync(cancellationToken)).ToList();

        // Архивные позиции тоже нужны: сейчас они нулевые, но в прошлом могли стоить денег.
        var positions = (await unitOfWork.Positions.ListAsync(cancellationToken)).ToList();

        // Проданное имущество тоже нужно: до даты продажи оно входило в капитал.
        var assets = (await unitOfWork.Assets.ListAsync(cancellationToken)).ToList();

        return new Snapshot(accounts, transactions, deals, positions, assets);
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a <= b ? a : b;

    private readonly record struct CapitalParts(decimal Accounts, decimal Portfolios, decimal Assets)
    {
        public decimal Total => Accounts + Portfolios + Assets;
    }

    /// <summary>Все данные, загруженные один раз; значение капитала считается для любой даты без новых запросов.</summary>
    private sealed class Snapshot(
        List<Account> accounts,
        List<Transaction> transactions,
        List<Deal> deals,
        List<Position> positions,
        List<Asset> assets)
    {
        private readonly ILookup<int, Deal> _dealsByPosition = deals.ToLookup(d => d.PositionId);

        public CapitalParts ValueAt(DateOnly asOf)
        {
            var accountsValue = accounts.Sum(a => BalanceCalculator.Calculate(a, transactions, deals, asOf));

            // Истории цен нет: количество на дату оценивается по текущей цене (упрощение, см. decisions.md).
            var portfoliosValue = positions.Sum(p =>
                PositionCalculator.Calculate(p.CurrentPrice, _dealsByPosition[p.Id].Where(d => d.Date <= asOf)).Value);

            // Даты покупки у имущества нет: оно считается всегда, пока не продано (упрощение, см. decisions.md).
            var assetsValue = assets.Sum(a => AssetCalculator.ValueAt(a, asOf));

            return new CapitalParts(accountsValue, portfoliosValue, assetsValue);
        }
    }
}