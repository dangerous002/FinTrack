using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.UnitTests.Domain;

// Правило 5: остаток = начальный баланс + доходы + входящие переводы − расходы − исходящие переводы.
public class BalanceCalculatorTests
{
    private static readonly DateOnly Day = new(2026, 11, 20);

    [Fact]
    public void Calculate_NoTransactions_ReturnsInitialBalance()
    {
        var account = MakeAccount(1, initialBalance: 1000m);

        var balance = BalanceCalculator.Calculate(account, []);

        Assert.Equal(1000m, balance);
    }

    [Fact]
    public void Calculate_IncomeAndExpense_AddsAndSubtracts()
    {
        var account = MakeAccount(1, initialBalance: 1000m);
        var transactions = new[]
        {
            MakeTransaction(TransactionType.Income, 500m, accountId: 1),
            MakeTransaction(TransactionType.Expense, 200m, accountId: 1)
        };

        var balance = BalanceCalculator.Calculate(account, transactions);

        Assert.Equal(1300m, balance);
    }

    [Fact]
    public void Calculate_OutgoingTransfer_DecreasesSourceAccount()
    {
        var account = MakeAccount(1, initialBalance: 1000m);
        var transactions = new[] { MakeTransaction(TransactionType.Transfer, 300m, accountId: 1, targetAccountId: 2) };

        var balance = BalanceCalculator.Calculate(account, transactions);

        Assert.Equal(700m, balance);
    }

    [Fact]
    public void Calculate_IncomingTransfer_IncreasesTargetAccount()
    {
        var account = MakeAccount(2, initialBalance: 50m);
        var transactions = new[] { MakeTransaction(TransactionType.Transfer, 300m, accountId: 1, targetAccountId: 2) };

        var balance = BalanceCalculator.Calculate(account, transactions);

        Assert.Equal(350m, balance);
    }

    [Fact]
    public void Calculate_TransactionsOfOtherAccounts_AreIgnored()
    {
        var account = MakeAccount(1, initialBalance: 100m);
        var transactions = new[]
        {
            MakeTransaction(TransactionType.Income, 999m, accountId: 7),
            MakeTransaction(TransactionType.Transfer, 500m, accountId: 7, targetAccountId: 8)
        };

        var balance = BalanceCalculator.Calculate(account, transactions);

        Assert.Equal(100m, balance);
    }

    private static Account MakeAccount(int id, decimal initialBalance) => new()
    {
        Id = id,
        Name = "Счёт",
        Type = AccountType.Debit,
        InitialBalance = initialBalance
    };

    private static Transaction MakeTransaction(
        TransactionType type,
        decimal amount,
        int accountId,
        int? targetAccountId = null) => new()
        {
            Date = Day,
            Type = type,
            Amount = amount,
            AccountId = accountId,
            TargetAccountId = targetAccountId
        };
}