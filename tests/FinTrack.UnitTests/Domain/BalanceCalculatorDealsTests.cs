using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.UnitTests.Domain;

public class BalanceCalculatorDealsTests
{
    private static Account CreateAccount(int id = 1, decimal initial = 1000m)
        => new() { Id = id, Name = "Брокерский", InitialBalance = initial };

    private static Deal CreateDeal(DealType type, decimal quantity, decimal price, int accountId = 1, int day = 1) => new()
    {
        AccountId = accountId,
        Type = type,
        Quantity = quantity,
        Price = price,
        Date = new DateOnly(2026, 11, day)
    };

    [Fact]
    public void Calculate_Buy_DecreasesBalanceByQuantityTimesPrice()
    {
        var balance = BalanceCalculator.Calculate(
            CreateAccount(),
            [],
            [CreateDeal(DealType.Buy, 2m, 100m)]);

        Assert.Equal(800m, balance);
    }

    [Fact]
    public void Calculate_Sell_IncreasesBalanceByQuantityTimesPrice()
    {
        var balance = BalanceCalculator.Calculate(
            CreateAccount(),
            [],
            [CreateDeal(DealType.Sell, 4m, 150m)]);

        Assert.Equal(1600m, balance);
    }

    [Fact]
    public void Calculate_DealOfAnotherAccount_IsIgnored()
    {
        var balance = BalanceCalculator.Calculate(
            CreateAccount(id: 1),
            [],
            [CreateDeal(DealType.Buy, 2m, 100m, accountId: 2)]);

        Assert.Equal(1000m, balance);
    }

    [Fact]
    public void Calculate_TransactionsAndDeals_AreSummed()
    {
        var income = new Transaction
        {
            AccountId = 1,
            Type = TransactionType.Income,
            Amount = 500m,
            Date = new DateOnly(2026, 11, 1)
        };

        var balance = BalanceCalculator.Calculate(
            CreateAccount(),
            [income],
            [CreateDeal(DealType.Buy, 3m, 100m), CreateDeal(DealType.Sell, 1m, 150m)]);

        // 1000 + 500 − 300 + 150
        Assert.Equal(1350m, balance);
    }

    [Fact]
    public void Calculate_AsOf_IgnoresLaterDeals()
    {
        var balance = BalanceCalculator.Calculate(
            CreateAccount(),
            [],
            [CreateDeal(DealType.Buy, 1m, 100m, day: 5), CreateDeal(DealType.Buy, 1m, 200m, day: 15)],
            new DateOnly(2026, 11, 10));

        Assert.Equal(900m, balance);
    }
}