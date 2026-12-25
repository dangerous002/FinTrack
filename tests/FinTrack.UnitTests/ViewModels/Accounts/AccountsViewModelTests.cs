using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class AccountsViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    [Fact]
    public void Constructor_LoadsAccountsGroupedByType()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        AddAccount(2, "Копилка", AccountType.Savings, 200m);

        var viewModel = CreateViewModel();

        Assert.Equal(["Дебетовые", "Накопительные"], viewModel.Groups.Select(g => g.Title));
        Assert.Equal(300m, viewModel.TotalBalance);
    }

    [Fact]
    public void ShowArchived_True_ShowsArchivedAccountsButKeepsThemOutOfTotal()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        AddAccount(2, "Старая", AccountType.Debit, 50m, archived: true);
        var viewModel = CreateViewModel();
        Assert.Equal(1, viewModel.Groups.Sum(g => g.Accounts.Count));

        viewModel.ShowArchived = true;

        Assert.Equal(2, viewModel.Groups.Sum(g => g.Accounts.Count));
        Assert.Equal(100m, viewModel.TotalBalance);
    }

    [Fact]
    public async Task AddCommand_OpensAccountForm()
    {
        var viewModel = CreateViewModel();

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal([typeof(AccountEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public void AccountsChangedMessage_ReloadsList()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        var viewModel = CreateViewModel();
        AddAccount(2, "Наличные", AccountType.Debit, 20m);

        _messenger.Send(new AccountsChanged());

        Assert.Equal(2, viewModel.Groups.Sum(g => g.Accounts.Count));
    }

    [Fact]
    public async Task DeleteCommand_AccountWithHistory_ShowsErrorAndKeepsAccount()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 11, 20),
            Type = TransactionType.Income,
            Amount = 10m,
            AccountId = 1
        });
        var viewModel = CreateViewModel();
        var account = viewModel.Groups[0].Accounts[0];

        await viewModel.DeleteCommand.ExecuteAsync(account);

        Assert.Single(_dialogs.Errors);
        Assert.Single(_factory.Data.Accounts);
    }

    [Fact]
    public async Task DeleteCommand_NotConfirmed_DoesNothing()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        _dialogs.ConfirmResult = false;
        var viewModel = CreateViewModel();

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Groups[0].Accounts[0]);

        Assert.Single(_factory.Data.Accounts);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public async Task ArchiveCommand_Confirmed_ArchivesAccount()
    {
        AddAccount(1, "Карта", AccountType.Debit, 100m);
        var viewModel = CreateViewModel();

        await viewModel.ArchiveCommand.ExecuteAsync(viewModel.Groups[0].Accounts[0]);

        Assert.True(Assert.Single(_factory.Data.Accounts).IsArchived);
    }

    private AccountsViewModel CreateViewModel()
        => new(new AccountService(_factory, _messenger), _dialogs, _messenger);

    private void AddAccount(int id, string name, AccountType type, decimal initialBalance, bool archived = false)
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
}