using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class GoalEditViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    public GoalEditViewModelTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Карта", Type = AccountType.Debit, InitialBalance = 100_000m },
            new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings, InitialBalance = 10_000m },
            new Account { Id = 3, Name = "Вклад", Type = AccountType.Deposit, InitialBalance = 0m },
            new Account { Id = 4, Name = "Старый", Type = AccountType.Savings, IsArchived = true }
        ]);
        _factory.Data.Portfolios.AddRange(
        [
            new Portfolio { Id = 1, Name = "Акции" },
            new Portfolio { Id = 2, Name = "Архив", IsArchived = true }
        ]);
    }

    private async Task<GoalEditViewModel> CreateAsync()
    {
        var viewModel = new GoalEditViewModel(
            new GoalService(_factory, _messenger),
            new AccountService(_factory, _messenger),
            new PortfolioService(_factory, _messenger),
            new FixedClock(Today));

        await viewModel.LoadOptionsCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task New_DefaultsToAccountBindingAndSixMonthDeadline()
    {
        var viewModel = await CreateAsync();

        Assert.Equal("Новая цель", viewModel.Title);
        Assert.True(viewModel.IsAccountBinding);
        Assert.True(viewModel.ShowAccountPicker);
        Assert.False(viewModel.ShowPortfolioPicker);
        Assert.Equal(Today.AddMonths(6).ToDateTime(TimeOnly.MinValue), viewModel.Deadline);
    }

    [Fact]
    public async Task AccountOptions_AreSavingsAndDepositsWithoutArchived()
    {
        var viewModel = await CreateAsync();

        Assert.Equal([2, 3], viewModel.AccountOptions.Select(a => a.Id).Order().ToArray());
    }

    [Fact]
    public async Task PortfolioOptions_ExcludeArchived()
    {
        var viewModel = await CreateAsync();

        Assert.Equal([1], viewModel.PortfolioOptions.Select(p => p.Id).ToArray());
    }

    [Fact]
    public async Task SwitchingToPortfolio_TogglesPickers()
    {
        var viewModel = await CreateAsync();

        viewModel.IsPortfolioBinding = true;

        Assert.False(viewModel.IsAccountBinding);
        Assert.False(viewModel.ShowAccountPicker);
        Assert.True(viewModel.ShowPortfolioPicker);
    }

    [Fact]
    public async Task Save_AccountGoal_CreatesGoalAndCloses()
    {
        var viewModel = await CreateAsync();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.Name = "Отпуск";
        viewModel.TargetText = "50 000";
        viewModel.AccountId = 2;
        await viewModel.SaveCommand.ExecuteAsync(null);

        var goal = Assert.Single(_factory.Data.Goals);
        Assert.Equal("Отпуск", goal.Name);
        Assert.Equal(50_000m, goal.TargetAmount);
        Assert.Equal(Today.AddMonths(6), goal.Deadline);
        Assert.Equal(2, goal.AccountId);
        Assert.Null(goal.PortfolioId);
        Assert.True(closed);
    }

    [Fact]
    public async Task Save_PortfolioGoal_CreatesGoal()
    {
        var viewModel = await CreateAsync();

        viewModel.IsPortfolioBinding = true;
        viewModel.Name = "Пенсия";
        viewModel.TargetText = "1000000";
        viewModel.PortfolioId = 1;
        await viewModel.SaveCommand.ExecuteAsync(null);

        var goal = Assert.Single(_factory.Data.Goals);
        Assert.Equal(1, goal.PortfolioId);
        Assert.Null(goal.AccountId);
    }

    [Fact]
    public async Task Save_AccountNotSelected_ShowsError()
    {
        var viewModel = await CreateAsync();

        viewModel.Name = "Отпуск";
        viewModel.TargetText = "50000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Выберите накопительный счёт или вклад.", viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Goals);
    }

    [Fact]
    public async Task Save_TargetIsNotANumber_ShowsError()
    {
        var viewModel = await CreateAsync();

        viewModel.Name = "Отпуск";
        viewModel.TargetText = "abc";
        viewModel.AccountId = 2;
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Goals);
    }

    [Fact]
    public async Task Save_EmptyName_HasValidationErrorsAndSavesNothing()
    {
        var viewModel = await CreateAsync();

        viewModel.TargetText = "50000";
        viewModel.AccountId = 2;
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasErrors);
        Assert.Empty(_factory.Data.Goals);
    }

    [Fact]
    public async Task Load_FillsFormAndLocksBinding()
    {
        var viewModel = await CreateAsync();

        viewModel.Load(ProgressOf(goalId: 7));

        Assert.True(viewModel.IsEditing);
        Assert.Equal("Изменение цели", viewModel.Title);
        Assert.Equal("Отпуск", viewModel.Name);
        Assert.Equal("50000", viewModel.TargetText);
        Assert.False(viewModel.IsBindingEditable);
        Assert.False(viewModel.ShowAccountPicker);
        Assert.Equal("Привязка: счёт «Накопительный»", viewModel.BindingCaption);
    }

    [Fact]
    public async Task Save_Editing_UpdatesGoalButKeepsBinding()
    {
        _factory.Data.Goals.Add(new Goal
        {
            Id = 7,
            Name = "Отпуск",
            TargetAmount = 50_000m,
            Deadline = Today.AddDays(60),
            AccountId = 2
        });
        var viewModel = await CreateAsync();
        viewModel.Load(ProgressOf(goalId: 7));

        viewModel.Name = "Поездка";
        viewModel.TargetText = "80000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var goal = _factory.Data.Goals.Single();
        Assert.Equal("Поездка", goal.Name);
        Assert.Equal(80_000m, goal.TargetAmount);
        Assert.Equal(2, goal.AccountId);
    }

    private static GoalProgressDto ProgressOf(int goalId)
        => new(goalId, "Отпуск", 50_000m, Today.AddDays(60), 2, null, "Накопительный",
            10_000m, 40_000m, 20m, GoalStatus.InProgress, 20_000m);
}