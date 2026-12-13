using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.UnitTests.Domain;

// Остаток «на дату» нужен для изменения чистого капитала к прошлому периоду.
public class BalanceCalculatorAsOfTests
{
    private static readonly Account Account = new() { Id = 1, InitialBalance = 1000m };

    private static readonly Transaction[] Transactions =
    [
        new() { Id = 1, Date = new DateOnly(2026, 11, 10), Type = TransactionType.Income, Amount = 500m, AccountId = 1 },
        new() { Id = 2, Date = new DateOnly(2026, 11, 20), Type = TransactionType.Expense, Amount = 200m, AccountId = 1 }
    ];

    [Fact]
    public void Calculate_AsOfDate_IgnoresLaterTransactions()
    {
        var balance = BalanceCalculator.Calculate(Account, Transactions, new DateOnly(2026, 11, 15));

        Assert.Equal(1500m, balance);
    }

    [Fact]
    public void Calculate_AsOfDate_IncludesTransactionsOnThatDay()
    {
        var balance = BalanceCalculator.Calculate(Account, Transactions, new DateOnly(2026, 11, 20));

        Assert.Equal(1300m, balance);
    }

    [Fact]
    public void Calculate_AsOfDateBeforeAllTransactions_ReturnsInitialBalance()
    {
        var balance = BalanceCalculator.Calculate(Account, Transactions, new DateOnly(2026, 11, 1));

        Assert.Equal(1000m, balance);
    }

    [Fact]
    public void Calculate_AsOfDate_IncomingTransferCountsFromItsDay()
    {
        var target = new Account { Id = 2, InitialBalance = 0m };
        Transaction[] transfers =
        [
            new() { Id = 3, Date = new DateOnly(2026, 11, 10), Type = TransactionType.Transfer, Amount = 100m, AccountId = 1, TargetAccountId = 2 }
        ];

        Assert.Equal(0m, BalanceCalculator.Calculate(target, transfers, new DateOnly(2026, 11, 9)));
        Assert.Equal(100m, BalanceCalculator.Calculate(target, transfers, new DateOnly(2026, 11, 10)));
    }
}