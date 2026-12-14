using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class AccountsWidgetViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    [Fact]
    public async Task Load_ShowsActiveAccountsByBalanceDescending_AndTotal()
    {
        AddAccount(1, "Карта", 500m);
        AddAccount(2, "Накопительный", 1000m, AccountType.Savings);
        AddAccount(3, "Старый", 10000m, archived: true);
        AddExpense(1, 200m);

        var widget = await CreateWidgetAsync();

        Assert.Equal(["Накопительный", "Карта"], widget.Items.Select(a => a.Name));
        Assert.Equal(1300m, widget.Total); // 300 + 1000, архивный не считается
        Assert.True(widget.HasItems);
        Assert.False(widget.HasHidden);
    }

    [Fact]
    public async Task Load_MoreThanFiveAccounts_ShowsFiveAndCountsHidden()
    {
        for (var i = 1; i <= 7; i++)
        {
            AddAccount(i, $"Счёт {i}", i * 100m);
        }

        var widget = await CreateWidgetAsync();

        Assert.Equal(5, widget.Items.Count);
        Assert.Equal("Счёт 7", widget.Items[0].Name);
        Assert.Equal(2, widget.HiddenCount);
        Assert.True(widget.HasHidden);
        Assert.Equal(2800m, widget.Total); // сумма всех семи, а не только показанных
    }

    [Fact]
    public async Task Load_NoAccounts_HasNoItems()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasItems);
        Assert.Equal(0m, widget.Total);
    }

    [Fact]
    public async Task TransactionsChanged_ReloadsBalances()
    {
        AddAccount(1, "Карта", 500m);
        var widget = await CreateWidgetAsync();

        AddExpense(1, 100m);
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.Equal(400m, widget.Total);
    }

    [Fact]
    public async Task AccountsChanged_ReloadsList()
    {
        var widget = await CreateWidgetAsync();
        Assert.False(widget.HasItems);

        AddAccount(1, "Карта", 500m);
        _messenger.Send(new AccountsChanged());
        await Settle(widget);

        Assert.True(widget.HasItems);
    }

    private async Task<AccountsWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new AccountsWidgetViewModel(new AccountService(_factory, _messenger), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(AccountsWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddAccount(
        int id,
        string name,
        decimal initialBalance,
        AccountType type = AccountType.Debit,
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

    private void AddExpense(int accountId, decimal amount)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _factory.Data.Transactions.Count + 1,
            Date = new DateOnly(2026, 11, 5),
            Type = TransactionType.Expense,
            Amount = amount,
            AccountId = accountId,
            CategoryId = 10
        });
    }
}