using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правило 12 (первая версия: только счета; портфели добавятся в неделе 6).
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