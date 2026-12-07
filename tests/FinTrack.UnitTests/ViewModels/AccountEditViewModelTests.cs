using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class AccountEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly AccountEditViewModel _viewModel;

    public AccountEditViewModelTests()
    {
        var service = new AccountService(_factory, new StrongReferenceMessenger());
        _viewModel = new AccountEditViewModel(service);
    }

    [Fact]
    public async Task Save_NewDebitAccount_CreatesAccountWithParsedBalance()
    {
        _viewModel.Name = "Карта";
        _viewModel.InitialBalanceText = "1500,50";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var account = Assert.Single(_factory.Data.Accounts);
        Assert.Equal(AccountType.Debit, account.Type);
        Assert.Equal(1500.50m, account.InitialBalance);
    }

    [Fact]
    public async Task Save_InvalidBalanceText_ShowsErrorAndCreatesNothing()
    {
        _viewModel.Name = "Карта";
        _viewModel.InitialBalanceText = "abc";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(_viewModel.HasErrors);
        Assert.Empty(_factory.Data.Accounts);
    }

    [Fact]
    public async Task Save_Deposit_ParsesRateAndTerm()
    {
        _viewModel.Name = "Вклад";
        _viewModel.IsDeposit = true;
        _viewModel.InitialBalanceText = "100000";
        _viewModel.InterestRateText = "14,5";
        _viewModel.TermMonthsText = "6";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var account = Assert.Single(_factory.Data.Accounts);
        Assert.Equal(14.5m, account.InterestRate);
        Assert.Equal(6, account.TermMonths);
    }

    [Fact]
    public async Task Save_EditingExistingAccount_UpdatesIt()
    {
        _factory.Data.Accounts.Add(new Account
        {
            Id = 5,
            Name = "Старое",
            Type = AccountType.Debit,
            InitialBalance = 100m
        });
        _viewModel.Load(new AccountBalanceDto(5, "Старое", AccountType.Debit, 100m, 100m, null, null, false));
        _viewModel.Name = "Новое";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Новое", Assert.Single(_factory.Data.Accounts).Name);
        Assert.True(_viewModel.IsEditing);
        Assert.False(_viewModel.IsTypeEditable);
    }

    [Fact]
    public void SwitchingFromDepositToDebit_ClearsRateAndTerm()
    {
        _viewModel.IsDeposit = true;
        _viewModel.InterestRateText = "10";
        _viewModel.TermMonthsText = "12";

        _viewModel.IsDebit = true;

        Assert.Equal(string.Empty, _viewModel.InterestRateText);
        Assert.Equal(string.Empty, _viewModel.TermMonthsText);
    }
}