using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правило 12: остатки счетов плюс стоимость портфелей (имущество проверяется в NetWorthServiceAssetTests).
public class NetWorthServiceTests
{
    private static readonly Period November = Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 1));
    private static readonly DateOnly Later = new(2026, 12, 15); // «сегодня» после конца ноября

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly NetWorthService _service;
    private int _nextId = 1;

    public NetWorthServiceTests()
    {
        _service = new NetWorthService(_factory);

        _factory.Data.Accounts.Add(new Account
        {
            Id = 1,
            Name = "Карта",
            Type = AccountType.Debit,
            InitialBalance = 500m
        });
        _factory.Data.Accounts.Add(new Account
        {
            Id = 2,
            Name = "Накопительный",
            Type = AccountType.Savings,
            InitialBalance = 0m
        });
        _factory.Data.Accounts.Add(new Account
        {
            Id = 3,
            Name = "Старый",
            Type = AccountType.Debit,
            InitialBalance = 10000m,
            IsArchived = true
        });

        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
    }

    [Fact]
    public async Task GetNetWorth_SumsActiveAccountBalances_AndExcludesArchived()
    {
        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(500m, result.Value);
    }

    [Fact]
    public async Task GetNetWorth_PastPeriod_UsesBalanceAtPeriodEnd()
    {
        AddTransaction(TransactionType.Income, 500m, new DateOnly(2026, 10, 10));
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 11, 5));
        var october = Period.Containing(PeriodKind.Month, new DateOnly(2026, 10, 1));

        var result = await _service.GetNetWorthAsync(october, Later);

        Assert.Equal(1000m, result.Value);   // 500 + 500, ноябрьский расход ещё не учитывается
        Assert.Equal(500m, result.Change);   // к концу сентября было 500
        Assert.Equal(100m, result.ChangePercent);
    }

    [Fact]
    public async Task GetNetWorth_CurrentPeriod_UsesTodayInsteadOfPeriodEnd()
    {
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 11, 5));
        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, 25)); // после «сегодня»

        var result = await _service.GetNetWorthAsync(November, today: new DateOnly(2026, 11, 20));

        Assert.Equal(300m, result.Value);
        Assert.Equal(-200m, result.Change);
        Assert.Equal(-40m, result.ChangePercent);
    }

    [Fact]
    public async Task GetNetWorth_CalculatesChangeToPreviousPeriodEnd()
    {
        AddTransaction(TransactionType.Income, 500m, new DateOnly(2026, 10, 10)); // к 31 октября: 1000
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 11, 5)); // к 30 ноября: 800

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(800m, result.Value);
        Assert.Equal(-200m, result.Change);
        Assert.Equal(-20m, result.ChangePercent);
    }

    [Fact]
    public async Task GetNetWorth_TransferBetweenActiveAccounts_DoesNotChangeTotal()
    {
        AddTransaction(TransactionType.Transfer, 300m, new DateOnly(2026, 11, 5), targetAccountId: 2);

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(500m, result.Value);
        Assert.Equal(0m, result.Change);
    }

    [Fact]
    public async Task GetNetWorth_PreviousValueIsZero_HasNoChangePercent()
    {
        _factory.Data.Accounts.Single(a => a.Id == 1).InitialBalance = 0m;
        AddTransaction(TransactionType.Income, 100m, new DateOnly(2026, 11, 5));

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(100m, result.Change);
        Assert.Null(result.ChangePercent);
    }

    // ---------- Портфели (правило 12) ----------

    [Fact]
    public async Task GetNetWorth_AddsPortfolioValue()
    {
        AddPosition(price: 125m);
        AddDeal(1, DealType.Buy, 10m, 100m, new DateOnly(2026, 10, 15));   // со счёта ушло 1 000

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(-500m, result.AccountsValue);     // 500 − 1 000
        Assert.Equal(1_250m, result.PortfoliosValue);  // 10 × 125
        Assert.Equal(750m, result.Value);
    }

    [Fact]
    public async Task GetNetWorth_BuyingAtCurrentPrice_DoesNotChangeCapital()
    {
        AddPosition(price: 100m);
        AddDeal(1, DealType.Buy, 10m, 100m, new DateOnly(2026, 10, 15));

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(500m, result.Value);
    }

    [Fact]
    public async Task GetNetWorth_CountsDealsOnlyUpToPeriodEnd()
    {
        AddPosition(price: 125m);
        AddDeal(1, DealType.Buy, 10m, 100m, new DateOnly(2026, 11, 5));

        var result = await _service.GetNetWorthAsync(November, Later);

        // К концу октября сделки ещё не было: капитал 500. К концу ноября: −500 + 1 250 = 750.
        Assert.Equal(750m, result.Value);
        Assert.Equal(250m, result.Change);
        Assert.Equal(50m, result.ChangePercent);
    }

    [Fact]
    public async Task GetNetWorth_ArchivedSoldOutPosition_StillCountsInThePast()
    {
        AddPosition(price: 125m, archived: true);
        AddDeal(1, DealType.Buy, 10m, 100m, new DateOnly(2026, 10, 10));
        AddDeal(2, DealType.Sell, 10m, 120m, new DateOnly(2026, 11, 10));
        var october = Period.Containing(PeriodKind.Month, new DateOnly(2026, 10, 1));

        var inOctober = await _service.GetNetWorthAsync(october, Later);
        var inNovember = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(750m, inOctober.Value);    // −500 на счёте + 10 × 125
        Assert.Equal(700m, inNovember.Value);   // −500 + 1 200 от продажи, позиции больше нет
    }

    // ---------- История по месяцам ----------

    [Fact]
    public async Task GetHistory_Month_ReturnsSixMonthsEndingWithPeriodMonth()
    {
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 9, 5));
        AddTransaction(TransactionType.Income, 1_000m, new DateOnly(2026, 11, 3));

        var history = await _service.GetHistoryAsync(November, Later);

        Assert.Equal(
            [new DateOnly(2026, 6, 1), new DateOnly(2026, 7, 1), new DateOnly(2026, 8, 1),
             new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1)],
            history.Select(p => p.Month));
        Assert.Equal([500m, 500m, 500m, 300m, 300m, 1_300m], history.Select(p => p.Value));
    }

    [Fact]
    public async Task GetHistory_Year_ReturnsTwelveMonths()
    {
        var year = Period.Containing(PeriodKind.Year, new DateOnly(2026, 1, 1));

        var history = await _service.GetHistoryAsync(year, Later);

        Assert.Equal(12, history.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), history[0].Month);
        Assert.Equal(new DateOnly(2026, 12, 1), history[^1].Month);
    }

    [Fact]
    public async Task GetHistory_CurrentMonth_UsesTodayForLastPoint()
    {
        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, 25));   // после «сегодня»

        var history = await _service.GetHistoryAsync(November, today: new DateOnly(2026, 11, 20));

        Assert.Equal(new DateOnly(2026, 11, 1), history[^1].Month);
        Assert.Equal(500m, history[^1].Value);
    }

    [Fact]
    public async Task GetHistory_MonthsAfterToday_AreOmitted()
    {
        var year = Period.Containing(PeriodKind.Year, new DateOnly(2026, 1, 1));

        var history = await _service.GetHistoryAsync(year, today: new DateOnly(2026, 11, 20));

        Assert.Equal(11, history.Count);
        Assert.Equal(new DateOnly(2026, 11, 1), history[^1].Month);
    }

    [Fact]
    public async Task GetHistory_IncludesPortfolioValueFromTheMonthOfTheDeal()
    {
        AddPosition(price: 125m);
        AddDeal(1, DealType.Buy, 10m, 100m, new DateOnly(2026, 10, 15));

        var history = await _service.GetHistoryAsync(November, Later);
        var byMonth = history.ToDictionary(p => p.Month, p => p.Value);

        Assert.Equal(500m, byMonth[new DateOnly(2026, 9, 1)]);
        Assert.Equal(750m, byMonth[new DateOnly(2026, 10, 1)]);
        Assert.Equal(750m, byMonth[new DateOnly(2026, 11, 1)]);
    }

    private void AddPosition(decimal price, bool archived = false)
        => _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Сбербанк",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = price,
            IsArchived = archived
        });

    private void AddDeal(int id, DealType type, decimal quantity, decimal price, DateOnly date)
        => _factory.Data.Deals.Add(new Deal
        {
            Id = id,
            PositionId = 1,
            AccountId = 1,
            Date = date,
            Type = type,
            Quantity = quantity,
            Price = price
        });

    private void AddTransaction(
        TransactionType type,
        decimal amount,
        DateOnly date,
        int? targetAccountId = null)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = type,
            Amount = amount,
            AccountId = 1,
            TargetAccountId = targetAccountId,
            CategoryId = type == TransactionType.Transfer ? null : 10
        });
    }
}