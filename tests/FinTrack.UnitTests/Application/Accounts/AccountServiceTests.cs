using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правила 5 и 8 из ТЗ (правило 3 проверяется в TransactionServiceTests).
public class AccountServiceTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _service = new AccountService(_factory, _messenger);
    }

    [Fact]
    public async Task GetBalancesAsync_ComputesBalanceFromTransactions()
    {
        AddAccount(1, initialBalance: 1000m);
        AddAccount(2, "Накопительный", AccountType.Savings);
        AddTransaction(1, TransactionType.Income, 500m, accountId: 1);
        AddTransaction(2, TransactionType.Expense, 200m, accountId: 1);
        AddTransaction(3, TransactionType.Transfer, 100m, accountId: 1, targetAccountId: 2);

        var balances = await _service.GetBalancesAsync(includeArchived: false);

        Assert.Equal(1200m, balances.Single(a => a.Id == 1).Balance);
        Assert.Equal(100m, balances.Single(a => a.Id == 2).Balance);
    }

    [Fact]
    public async Task GetBalancesAsync_ByDefault_ExcludesArchivedAccounts()
    {
        AddAccount(1);
        AddAccount(2, "Старый", archived: true);

        var balances = await _service.GetBalancesAsync(includeArchived: false);

        Assert.Equal([1], balances.Select(a => a.Id));
    }

    [Fact]
    public async Task GetBalancesAsync_WhenRequested_IncludesArchivedAccounts()
    {
        AddAccount(1);
        AddAccount(2, "Старый", archived: true);

        var balances = await _service.GetBalancesAsync(includeArchived: true);

        Assert.Equal(2, balances.Count);
    }

    [Fact]
    public async Task GetBalancesAsync_TransferFromArchivedAccount_StillIncreasesActiveAccount()
    {
        AddAccount(1, "Активный");
        AddAccount(2, "Старый", archived: true);
        AddTransaction(1, TransactionType.Transfer, 300m, accountId: 2, targetAccountId: 1);

        var balances = await _service.GetBalancesAsync(includeArchived: false);

        Assert.Equal(300m, Assert.Single(balances).Balance);
    }

    [Fact]
    public async Task GetBalancesAsync_TransferToSameAccount_DoesNotChangeBalance()
    {
        AddAccount(1, initialBalance: 500m);
        AddTransaction(1, TransactionType.Transfer, 100m, accountId: 1, targetAccountId: 1);

        var balances = await _service.GetBalancesAsync(includeArchived: false);

        Assert.Equal(500m, Assert.Single(balances).Balance);
    }

    [Fact]
    public async Task CreateAsync_ValidDebitAccount_AddsAccountAndSendsMessage()
    {
        var received = 0;
        _messenger.Register<AccountsChanged>(new object(), (_, _) => received++);

        var created = await _service.CreateAsync(
            new CreateAccountRequest("Карта", AccountType.Debit, 1500m, null, null));

        Assert.Equal("Карта", Assert.Single(_factory.Data.Accounts).Name);
        Assert.Equal(1500m, created.Balance);
        Assert.Equal(1, received);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsBusinessRuleException()
    {
        var request = new CreateAccountRequest("  ", AccountType.Debit, 0m, null, null);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));

        Assert.Empty(_factory.Data.Accounts);
    }

    [Fact]
    public async Task CreateAsync_NonDepositWithRate_ThrowsBusinessRuleException()
    {
        var request = new CreateAccountRequest("Карта", AccountType.Debit, 0m, 12m, null);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task DeleteAsync_AccountWithHistory_ThrowsAndKeepsAccount()
    {
        AddAccount(1);
        AddTransaction(1, TransactionType.Income, 100m, accountId: 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(1));

        Assert.Single(_factory.Data.Accounts);
    }

    [Fact]
    public async Task DeleteAsync_AccountWithoutHistory_RemovesAccount()
    {
        AddAccount(1);

        await _service.DeleteAsync(1);

        Assert.Empty(_factory.Data.Accounts);
    }

    [Fact]
    public async Task ArchiveAsync_MarksAccountArchivedAndKeepsIt()
    {
        AddAccount(1);
        AddTransaction(1, TransactionType.Income, 100m, accountId: 1);

        await _service.ArchiveAsync(1);

        Assert.True(Assert.Single(_factory.Data.Accounts).IsArchived);
    }

    private void AddAccount(
        int id,
        string name = "Карта",
        AccountType type = AccountType.Debit,
        decimal initialBalance = 0m,
        bool archived = false)
    {
        _factory.Data.Accounts.Add(new Account
        {
            Id = id,
            Name = name,
            Type = type,
            InitialBalance = initialBalance,
            IsArchived = archived
        });
    }

    private void AddTransaction(
        int id,
        TransactionType type,
        decimal amount,
        int accountId,
        int? targetAccountId = null)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = id,
            Date = new DateOnly(2026, 11, 20),
            Type = type,
            Amount = amount,
            AccountId = accountId,
            TargetAccountId = targetAccountId
        });
    }
}