using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class GoalsViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    public GoalsViewModelTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Карта", Type = AccountType.Debit, InitialBalance = 100_000m },
            new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings, InitialBalance = 10_000m }
        ]);
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
    }

    private GoalsViewModel Create()
        => new(new GoalService(_factory, _messenger), _dialogs, new FixedClock(Today), _messenger);

    private void AddGoal(int id, string name, decimal target, DateOnly deadline, int? accountId = null, int? portfolioId = null)
        => _factory.Data.Goals.Add(new Goal
        {
            Id = id,
            Name = name,
            TargetAmount = target,
            Deadline = deadline,
            AccountId = accountId,
            PortfolioId = portfolioId
        });

    private async Task<GoalsViewModel> LoadedAsync()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task Load_OrdersByDeadlineAndFillsTexts()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);
        AddGoal(2, "Ноутбук", 8_000m, Today.AddDays(30), accountId: 2);

        var viewModel = await LoadedAsync();

        Assert.Equal(["Ноутбук", "Отпуск"], viewModel.Items.Select(i => i.Name).ToArray());

        var holiday = viewModel.Items.Single(i => i.Name == "Отпуск");
        Assert.Equal("Счёт «Накопительный»", holiday.SourceText);
        Assert.Equal($"до {TextFormats.ShortDate(Today.AddDays(60), Today)}", holiday.DeadlineText);
        Assert.Equal("Осталось 60 дн.", holiday.DaysLeftText);
        Assert.Equal(MoneyConverter.FormatMoney(10_000m), holiday.CurrentText);
        Assert.Equal(MoneyConverter.FormatMoney(40_000m), holiday.TargetText);
        Assert.Equal("25\u00A0%", holiday.PercentText);
        Assert.Equal(25d, holiday.Percent);
        Assert.Equal($"Откладывать {MoneyConverter.FormatMoney(15_000m)} в месяц", holiday.ContributionText);
        Assert.True(holiday.IsInProgress);
    }

    [Fact]
    public async Task Load_AchievedGoal_HasAchievedFlagAndText()
    {
        AddGoal(1, "Подушка", 8_000m, Today.AddDays(30), accountId: 2);   // на счёте 10 000

        var goal = (await LoadedAsync()).Items.Single();

        Assert.True(goal.IsAchieved);
        Assert.Equal("Достигнута", goal.StatusText);
        Assert.Equal("Цель достигнута", goal.ContributionText);
        Assert.Equal("100\u00A0%", goal.PercentText);
    }

    [Fact]
    public async Task Load_OverdueGoal_HasOverdueFlagAndText()
    {
        AddGoal(1, "Отпуск", 50_000m, Today.AddDays(-3), accountId: 2);

        var goal = (await LoadedAsync()).Items.Single();

        Assert.True(goal.IsOverdue);
        Assert.Equal("Срок прошёл", goal.StatusText);
        Assert.Equal("Просрочено на 3 дн.", goal.DaysLeftText);
        Assert.Equal($"Осталось накопить {MoneyConverter.FormatMoney(40_000m)}", goal.ContributionText);
    }

    [Fact]
    public async Task Load_NoGoals_IsEmpty()
    {
        var viewModel = await LoadedAsync();

        Assert.True(viewModel.IsEmpty);
        Assert.Equal("0 из 0", viewModel.AchievedText);
        Assert.Equal("—", viewModel.MonthlyTotalText);
    }

    [Fact]
    public async Task Load_Summary_CountsAchievedAndSumsMonthlyContributions()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);   // 15 000 в месяц
        AddGoal(2, "Ноутбук", 8_000m, Today.AddDays(30), accountId: 2);   // уже достигнута

        var viewModel = await LoadedAsync();

        Assert.Equal("1 из 2", viewModel.AchievedText);
        Assert.Equal(MoneyConverter.FormatMoney(15_000m), viewModel.MonthlyTotalText);
    }

    [Fact]
    public async Task GoalsChanged_ReloadsList()
    {
        var viewModel = await LoadedAsync();
        Assert.True(viewModel.IsEmpty);

        await new GoalService(_factory, _messenger).CreateAsync(
            new CreateGoalRequest("Отпуск", 40_000m, Today.AddDays(60), 2, null));

        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task AccountsChanged_RecalculatesProgress()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);
        var viewModel = await LoadedAsync();
        Assert.Equal("25\u00A0%", viewModel.Items.Single().PercentText);

        _factory.Data.Accounts.Single(a => a.Id == 2).InitialBalance = 20_000m;
        _messenger.Send(new AccountsChanged());

        Assert.Equal("50\u00A0%", viewModel.Items.Single().PercentText);
    }

    [Fact]
    public async Task InvestmentsChanged_RecalculatesPortfolioGoal()
    {
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Сбербанк",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 100m
        });
        _factory.Data.Deals.Add(new Deal
        {
            Id = 1,
            PositionId = 1,
            AccountId = 1,
            Date = Today,
            Type = DealType.Buy,
            Quantity = 10m,
            Price = 100m
        });
        AddGoal(1, "Пенсия", 4_000m, Today.AddDays(60), portfolioId: 1);
        var viewModel = await LoadedAsync();
        Assert.Equal("25\u00A0%", viewModel.Items.Single().PercentText);

        _factory.Data.Positions.Single().CurrentPrice = 200m;
        _messenger.Send(new InvestmentsChanged());

        Assert.Equal("50\u00A0%", viewModel.Items.Single().PercentText);
    }

    [Fact]
    public async Task AddCommand_OpensGoalForm()
    {
        var viewModel = Create();

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(typeof(GoalEditViewModel), Assert.Single(_dialogs.ShownDialogs));
    }

    [Fact]
    public async Task EditCommand_OpensGoalForm()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);
        var viewModel = await LoadedAsync();

        await viewModel.EditCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Equal(typeof(GoalEditViewModel), Assert.Single(_dialogs.ShownDialogs));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_RemovesGoal()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);
        var viewModel = await LoadedAsync();
        _dialogs.ConfirmResult = true;

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Empty(_factory.Data.Goals);
        Assert.True(viewModel.IsEmpty);
    }

    [Fact]
    public async Task DeleteCommand_NotConfirmed_KeepsGoal()
    {
        AddGoal(1, "Отпуск", 40_000m, Today.AddDays(60), accountId: 2);
        var viewModel = await LoadedAsync();
        _dialogs.ConfirmResult = false;

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Single(_factory.Data.Goals);
    }
}