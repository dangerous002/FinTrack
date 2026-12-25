using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class TransactionsViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    public TransactionsViewModelTests()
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
    public void Constructor_LoadsTransactionsNewestFirst()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        AddTransaction(2, TransactionType.Income, 1000m, day: 10);

        var viewModel = CreateViewModel();

        Assert.Equal([2, 1], viewModel.Items.Select(i => i.Transaction.Id));
        Assert.Equal(2, viewModel.FoundCount);
    }

    [Fact]
    public void Constructor_CalculatesIncomeAndExpenseTotals_WithoutTransfers()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        AddTransaction(2, TransactionType.Income, 1000m, day: 10);
        AddTransaction(3, TransactionType.Transfer, 300m, day: 11);

        var viewModel = CreateViewModel();

        Assert.Equal(1000m, viewModel.TotalIncome);
        Assert.Equal(100m, viewModel.TotalExpense);
    }

    [Fact]
    public void Filter_ByType_ShowsOnlyThatType()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        AddTransaction(2, TransactionType.Income, 1000m, day: 10);
        var viewModel = CreateViewModel();

        viewModel.Filter.Type = TransactionType.Income;

        Assert.Equal(TransactionType.Income, Assert.Single(viewModel.Items).Transaction.Type);
    }

    [Fact]
    public void ResetFilterCommand_ClearsConditionsAndShowsAll()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        AddTransaction(2, TransactionType.Income, 1000m, day: 10);
        var viewModel = CreateViewModel();
        viewModel.Filter.Type = TransactionType.Income;

        viewModel.ResetFilterCommand.Execute(null);

        Assert.Null(viewModel.Filter.Type);
        Assert.Equal(2, viewModel.Items.Count);
    }

    [Fact]
    public void TransactionsChangedMessage_ReloadsList()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        var viewModel = CreateViewModel();
        AddTransaction(2, TransactionType.Income, 1000m, day: 10);

        _messenger.Send(new TransactionsChanged());

        Assert.Equal(2, viewModel.Items.Count);
    }

    [Fact]
    public async Task AddCommand_OpensTransactionForm()
    {
        var viewModel = CreateViewModel();

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal([typeof(TransactionEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public async Task EditCommand_OpensTransactionForm()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        var viewModel = CreateViewModel();

        await viewModel.EditCommand.ExecuteAsync(viewModel.Items[0].Transaction);

        Assert.Equal([typeof(TransactionEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_RemovesTransaction()
    {
        AddTransaction(1, TransactionType.Expense, 100m, day: 5);
        var viewModel = CreateViewModel();

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Items[0].Transaction);

        Assert.Empty(_factory.Data.Transactions);
    }

    private TransactionsViewModel CreateViewModel() => new(
        new TransactionService(_factory, _messenger),
        new AccountService(_factory, _messenger),
        new CategoryService(_factory, _messenger),
        _dialogs,
        _messenger);

    private void AddTransaction(int id, TransactionType type, decimal amount, int day)
    {
        var isTransfer = type == TransactionType.Transfer;
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = id,
            Date = new DateOnly(2026, 11, day),
            Type = type,
            Amount = amount,
            AccountId = 1,
            TargetAccountId = isTransfer ? 2 : null,
            CategoryId = isTransfer ? null : type == TransactionType.Income ? 20 : 10
        });
    }
}