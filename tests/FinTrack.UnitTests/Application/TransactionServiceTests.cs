using CommunityToolkit.Mvvm.Messaging;
using Fintrack.Application.Dto;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правила 1–4 из ТЗ на уровне сервиса (правила 1 и 4 по структуре проверяет сама операция).
public class TransactionServiceTests
{
    private static readonly DateOnly Day = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly TransactionService _service;
    private int _received;

    public TransactionServiceTests()
    {
        _service = new TransactionService(_factory, _messenger);
        _messenger.Register<TransactionsChanged>(new object(), (_, _) => _received++);

        AddAccount(1, "Карта", AccountType.Debit);
        AddAccount(2, "Накопительный", AccountType.Savings);
        AddAccount(3, "Вклад", AccountType.Deposit);
        AddAccount(4, "Старая карта", AccountType.Debit, archived: true);

        AddCategory(10, "Питание", CategoryKind.Expense);
        AddCategory(11, "Продукты", CategoryKind.Expense, parentId: 10);
        AddCategory(12, "Старая", CategoryKind.Expense, archived: true);
        AddCategory(20, "Зарплата", CategoryKind.Income);
    }

    // ---------- Создание ----------

    [Fact]
    public async Task CreateAsync_Expense_AddsTransactionAndSendsMessage()
    {
        var created = await _service.CreateAsync(Expense(amount: 250m));

        var stored = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(250m, stored.Amount);
        Assert.Equal(TransactionType.Expense, stored.Type);
        Assert.Equal("Карта", created.AccountName);
        Assert.Equal("Питание", created.CategoryName);
        Assert.Equal(1, _received);
    }

    [Fact]
    public async Task CreateAsync_Income_OnDebitAccount_Succeeds()
    {
        await _service.CreateAsync(Income());

        Assert.Single(_factory.Data.Transactions);
    }

    [Fact]
    public async Task CreateAsync_Transfer_BetweenDifferentAccounts_Succeeds()
    {
        var created = await _service.CreateAsync(Transfer(from: 1, to: 2));

        Assert.Null(created.CategoryId);
        Assert.Equal("Накопительный", created.TargetAccountName);
        Assert.Single(_factory.Data.Transactions);
    }

    [Fact]
    public async Task CreateAsync_IncomeWithExpenseCategory_ThrowsAndAddsNothing() // правило 2
    {
        var request = Income() with { CategoryId = 10 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_ExpenseWithIncomeCategory_Throws() // правило 2
    {
        var request = Expense() with { CategoryId = 20 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Theory]
    [InlineData(2)] // накопительный
    [InlineData(3)] // вклад
    public async Task CreateAsync_ExpenseOnNonDebitAccount_Throws(int accountId) // правило 3
    {
        var request = Expense() with { AccountId = accountId };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_IncomeOnSavingsAccount_Throws() // правило 3
    {
        var request = Income() with { AccountId = 2 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_TransferToSameAccount_Throws() // правило 4
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Transfer(from: 1, to: 1)));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_TransferWithCategory_Throws() // правило 4
    {
        var request = Transfer(from: 1, to: 2) with { CategoryId = 10 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_AmountNotPositive_Throws() // правило 1
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(Expense(amount: 0m)));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_UnknownAccount_ThrowsNotFound()
    {
        var request = Expense() with { AccountId = 999 };

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ThrowsNotFound()
    {
        var request = Expense() with { CategoryId = 999 };

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_UnknownTargetAccount_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(Transfer(from: 1, to: 999)));
    }

    [Fact]
    public async Task CreateAsync_ArchivedAccount_Throws()
    {
        var request = Expense() with { AccountId = 4 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_ArchivedCategory_Throws()
    {
        var request = Expense() with { CategoryId = 12 };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        AssertNothingChanged();
    }

    // ---------- Изменение ----------

    [Fact]
    public async Task UpdateAsync_ChangesFieldsAndSendsMessage()
    {
        var created = await _service.CreateAsync(Expense(amount: 100m));
        _received = 0;

        await _service.UpdateAsync(new UpdateTransactionRequest(
            created.Id, Day, 500m, TransactionType.Expense, 1, null, 11, "Обновлено"));

        var stored = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(500m, stored.Amount);
        Assert.Equal(11, stored.CategoryId);
        Assert.Equal("Обновлено", stored.Note);
        Assert.Equal(1, _received);
    }

    [Fact]
    public async Task UpdateAsync_RuleViolation_KeepsOldData()
    {
        var created = await _service.CreateAsync(Expense(amount: 100m));
        _received = 0;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(
            new UpdateTransactionRequest(created.Id, Day, 100m, TransactionType.Expense, 2, null, 10, null)));

        Assert.Equal(1, Assert.Single(_factory.Data.Transactions).AccountId);
        Assert.Equal(0, _received);
    }

    [Fact]
    public async Task UpdateAsync_UnknownTransaction_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(
            new UpdateTransactionRequest(999, Day, 100m, TransactionType.Expense, 1, null, 10, null)));
    }

    // ---------- Удаление ----------

    [Fact]
    public async Task DeleteAsync_RemovesTransactionAndSendsMessage()
    {
        var created = await _service.CreateAsync(Expense());
        _received = 0;

        await _service.DeleteAsync(created.Id);

        Assert.Empty(_factory.Data.Transactions);
        Assert.Equal(1, _received);
    }

    [Fact]
    public async Task DeleteAsync_UnknownTransaction_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(999));
    }

    // ---------- Список ----------

    [Fact]
    public async Task QueryAsync_ReturnsNewestFirstWithNames()
    {
        await _service.CreateAsync(Expense(day: new DateOnly(2026, 11, 1)));
        await _service.CreateAsync(Expense(day: new DateOnly(2026, 11, 15)) with { CategoryId = 11 });

        var result = await _service.QueryAsync(new TransactionFilter());

        Assert.Equal([new DateOnly(2026, 11, 15), new DateOnly(2026, 11, 1)], result.Select(t => t.Date));
        Assert.Equal("Питание · Продукты", result[0].CategoryName);
        Assert.Equal("Карта", result[0].AccountName);
    }

    [Fact]
    public async Task QueryAsync_FiltersByType()
    {
        await _service.CreateAsync(Expense());
        await _service.CreateAsync(Income());

        var result = await _service.QueryAsync(new TransactionFilter(Type: TransactionType.Income));

        Assert.Equal(TransactionType.Income, Assert.Single(result).Type);
    }

    // ---------- Вспомогательное ----------

    private void AssertNothingChanged()
    {
        Assert.Empty(_factory.Data.Transactions);
        Assert.Equal(0, _received);
    }

    private static CreateTransactionRequest Expense(decimal amount = 100m, DateOnly? day = null)
        => new(day ?? Day, amount, TransactionType.Expense, 1, null, 10, null);

    private static CreateTransactionRequest Income()
        => new(Day, 1000m, TransactionType.Income, 1, null, 20, null);

    private static CreateTransactionRequest Transfer(int from, int to)
        => new(Day, 300m, TransactionType.Transfer, from, to, null, null);

    private void AddAccount(int id, string name, AccountType type, bool archived = false)
    {
        _factory.Data.Accounts.Add(new Account { Id = id, Name = name, Type = type, IsArchived = archived });
    }

    private void AddCategory(int id, string name, CategoryKind kind, int? parentId = null, bool archived = false)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = kind,
            ParentId = parentId,
            Color = "#2F5FD0",
            IsArchived = archived
        });
    }
}