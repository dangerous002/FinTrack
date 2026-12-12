using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.UnitTests.Domain;

// Правила 1 и 4 из ТЗ: то, что видно по самой операции, без обращения к базе.
public class TransactionTests
{
    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    [InlineData(TransactionType.Transfer)]
    public void EnsureValid_CorrectTransaction_DoesNotThrow(TransactionType type)
    {
        var transaction = Create(type);

        transaction.EnsureValid();
    }

    [Theory]
    [InlineData(TransactionType.Income, 0)]
    [InlineData(TransactionType.Expense, -1)]
    [InlineData(TransactionType.Transfer, 0)]
    public void EnsureValid_AmountNotPositive_Throws(TransactionType type, int amount)
    {
        var transaction = Create(type);
        transaction.Amount = amount;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    [Fact]
    public void EnsureValid_TransferToSameAccount_Throws()
    {
        var transaction = Create(TransactionType.Transfer);
        transaction.TargetAccountId = transaction.AccountId;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    [Fact]
    public void EnsureValid_TransferWithoutTargetAccount_Throws()
    {
        var transaction = Create(TransactionType.Transfer);
        transaction.TargetAccountId = null;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    [Fact]
    public void EnsureValid_TransferWithCategory_Throws()
    {
        var transaction = Create(TransactionType.Transfer);
        transaction.CategoryId = 5;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void EnsureValid_IncomeOrExpenseWithoutCategory_Throws(TransactionType type)
    {
        var transaction = Create(type);
        transaction.CategoryId = null;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void EnsureValid_IncomeOrExpenseWithTargetAccount_Throws(TransactionType type)
    {
        var transaction = Create(type);
        transaction.TargetAccountId = 2;

        Assert.Throws<BusinessRuleException>(transaction.EnsureValid);
    }

    private static Transaction Create(TransactionType type) => new()
    {
        Date = new DateOnly(2026, 11, 20),
        Type = type,
        Amount = 100m,
        AccountId = 1,
        TargetAccountId = type == TransactionType.Transfer ? 2 : null,
        CategoryId = type == TransactionType.Transfer ? null : 5
    };
}