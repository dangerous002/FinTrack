using CommunityToolkit.Mvvm.Messaging;
using Fintrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class TransactionEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly TransactionEditViewModel _viewModel;

    public TransactionEditViewModelTests()
    {
        var messenger = new StrongReferenceMessenger();

        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit });
        _factory.Data.Accounts.Add(new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings });
        _factory.Data.Accounts.Add(new Account
        {
            Id = 3,
            Name = "Старая карта",
            Type = AccountType.Debit,
            IsArchived = true
        });

        AddCategory(10, "Питание", CategoryKind.Expense);
        AddCategory(11, "Продукты", CategoryKind.Expense, parentId: 10);
        AddCategory(20, "Зарплата", CategoryKind.Income);

        _viewModel = new TransactionEditViewModel(
            new TransactionService(_factory, messenger),
            new AccountService(_factory, messenger),
            new CategoryService(_factory, messenger));
    }

    [Fact]
    public void Options_ForExpense_ContainOnlyActiveDebitAccountsAndExpenseCategories()
    {
        Assert.Equal([1], _viewModel.AccountOptions.Select(a => a.Id));
        Assert.Equal(["Питание", "Питание · Продукты"], _viewModel.CategoryOptions.Select(c => c.Name));
    }

    [Fact]
    public void Options_ForIncome_ContainIncomeCategories()
    {
        _viewModel.IsIncome = true;

        Assert.Equal(["Зарплата"], _viewModel.CategoryOptions.Select(c => c.Name));
    }

    [Fact]
    public void Options_ForTransfer_ContainAllActiveAccountsAndExcludeSourceFromTarget()
    {
        _viewModel.IsTransfer = true;
        _viewModel.AccountId = 1;

        Assert.Equal([1, 2], _viewModel.AccountOptions.Select(a => a.Id));
        Assert.Equal([2], _viewModel.TargetAccountOptions.Select(a => a.Id));
    }

    [Fact]
    public void ChangingType_ClearsCategory()
    {
        _viewModel.CategoryId = 10;

        _viewModel.IsIncome = true;

        Assert.Null(_viewModel.CategoryId);
    }

    [Fact]
    public void ChangingTypeToExpense_ClearsNonDebitAccount()
    {
        _viewModel.IsTransfer = true;
        _viewModel.AccountId = 2;

        _viewModel.IsExpense = true;

        Assert.Null(_viewModel.AccountId);
    }

    [Fact]
    public async Task Save_Expense_CreatesTransactionWithParsedAmount()
    {
        _viewModel.AmountText = "1 250,50";
        _viewModel.AccountId = 1;
        _viewModel.CategoryId = 10;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var stored = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(1250.50m, stored.Amount);
        Assert.Equal(TransactionType.Expense, stored.Type);
        Assert.Equal(10, stored.CategoryId);
    }

    [Fact]
    public async Task Save_Transfer_StoresTargetAccountWithoutCategory()
    {
        _viewModel.IsTransfer = true;
        _viewModel.AmountText = "500";
        _viewModel.AccountId = 1;
        _viewModel.TargetAccountId = 2;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var stored = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(2, stored.TargetAccountId);
        Assert.Null(stored.CategoryId);
    }

    [Fact]
    public async Task Save_AmountIsNotNumber_ShowsErrorAndCreatesNothing()
    {
        _viewModel.AmountText = "abc";
        _viewModel.AccountId = 1;
        _viewModel.CategoryId = 10;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.False(string.IsNullOrEmpty(_viewModel.ErrorMessage));
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task Save_EmptyAmount_HasValidationErrorAndCreatesNothing()
    {
        _viewModel.AccountId = 1;
        _viewModel.CategoryId = 10;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(_viewModel.HasErrors);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task Save_ServiceRuleViolation_ShowsErrorMessage()
    {
        // Расход с категорией дохода: форма такого не предлагает, но правило 2 держит сервис.
        _viewModel.AmountText = "100";
        _viewModel.AccountId = 1;
        _viewModel.CategoryId = 20;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.False(string.IsNullOrEmpty(_viewModel.ErrorMessage));
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task Load_FillsFormAndSaveUpdatesTransaction()
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 7,
            Date = new DateOnly(2026, 11, 20),
            Type = TransactionType.Expense,
            Amount = 100m,
            AccountId = 1,
            CategoryId = 10
        });
        var dto = new TransactionDto(
            7, new DateOnly(2026, 11, 20), 100m, TransactionType.Expense,
            1, "Карта", null, null, 10, "Питание", "#2F5FD0", null);

        _viewModel.Load(dto);
        _viewModel.AmountText = "450,25";
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Изменение операции", _viewModel.Title);
        Assert.Equal(450.25m, Assert.Single(_factory.Data.Transactions).Amount);
    }

    private void AddCategory(int id, string name, CategoryKind kind, int? parentId = null)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = kind,
            ParentId = parentId,
            Color = "#2F5FD0"
        });
    }
}