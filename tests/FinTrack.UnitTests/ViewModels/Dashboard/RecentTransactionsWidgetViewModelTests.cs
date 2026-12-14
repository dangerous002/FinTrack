using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class RecentTransactionsWidgetViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock).
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private int _nextId = 1;

    public RecentTransactionsWidgetViewModelTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit });
        _factory.Data.Accounts.Add(new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings });
        _factory.Data.Categories.Add(new Category
        {
            Id = 10,
            Name = "Питание",
            Kind = CategoryKind.Expense,
            Color = "#2F5FD0"
        });
        _factory.Data.Categories.Add(new Category
        {
            Id = 20,
            Name = "Зарплата",
            Kind = CategoryKind.Income,
            Color = "#3F9B4F"
        });
    }

    [Fact]
    public async Task Load_ShowsFiveNewestOperationsNewestFirst()
    {
        for (var day = 1; day <= 7; day++)
        {
            AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, day), categoryId: 10);
        }

        var widget = await CreateWidgetAsync();

        Assert.Equal(5, widget.Items.Count);
        Assert.Equal("Карта · 7 ноя", widget.Items[0].Subtitle);
        Assert.Equal("Карта · 3 ноя", widget.Items[4].Subtitle);
    }

    [Fact]
    public async Task Load_Expense_HasMinusAndCategory()
    {
        AddTransaction(TransactionType.Expense, 400m, new DateOnly(2026, 11, 5), categoryId: 10);

        var item = Assert.Single((await CreateWidgetAsync()).Items);

        Assert.Equal("Питание", item.Title);
        Assert.Equal("Карта · 5 ноя", item.Subtitle);
        Assert.Equal("\u2212400,00\u00A0₽", item.AmountText);
        Assert.Equal(TransactionType.Expense, item.Type);
        Assert.Equal("#2F5FD0", item.CategoryColor);
    }

    [Fact]
    public async Task Load_Income_HasPlus()
    {
        AddTransaction(TransactionType.Income, 1500m, new DateOnly(2026, 11, 5), categoryId: 20);

        var item = Assert.Single((await CreateWidgetAsync()).Items);

        Assert.Equal("Зарплата", item.Title);
        Assert.Equal("+1\u00A0500,00\u00A0₽", item.AmountText);
    }

    [Fact]
    public async Task Load_Transfer_ShowsBothAccountsAndNoSign()
    {
        AddTransaction(TransactionType.Transfer, 300m, new DateOnly(2026, 11, 6), targetAccountId: 2);

        var item = Assert.Single((await CreateWidgetAsync()).Items);

        Assert.Equal("Перевод", item.Title);
        Assert.Equal("Карта → Накопительный · 6 ноя", item.Subtitle);
        Assert.Equal("300,00\u00A0₽", item.AmountText);
        Assert.Null(item.CategoryColor);
    }

    [Fact]
    public async Task Load_OperationFromPreviousYear_ShowsYear()
    {
        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2025, 12, 5), categoryId: 10);

        var item = Assert.Single((await CreateWidgetAsync()).Items);

        Assert.Equal("Карта · 5 дек 2025", item.Subtitle);
    }

    [Fact]
    public async Task Load_NoOperations_HasNoItems()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasItems);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();

        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, 5), categoryId: 10);
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.True(widget.HasItems);
    }

    [Fact]
    public async Task CategoriesChanged_ReloadsTitles()
    {
        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, 5), categoryId: 10);
        var widget = await CreateWidgetAsync();

        _factory.Data.Categories.Single(c => c.Id == 10).Name = "Еда";
        _messenger.Send(new CategoriesChanged());
        await Settle(widget);

        Assert.Equal("Еда", Assert.Single(widget.Items).Title);
    }

    private async Task<RecentTransactionsWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new RecentTransactionsWidgetViewModel(
            new TransactionService(_factory, _messenger), new FixedClock(), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(RecentTransactionsWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddTransaction(
        TransactionType type,
        decimal amount,
        DateOnly date,
        int? categoryId = null,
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
            CategoryId = categoryId
        });
    }
}