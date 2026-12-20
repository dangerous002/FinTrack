using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Forecasting;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

// Экран создаёт диаграммы LiveCharts, а их инициализация не потокобезопасна.
[Collection("LiveCharts")]
public class AnalyticsViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock): выбран ноябрь 2026.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly PeriodSelectorViewModel _period;
    private int _nextId = 1;

    public AnalyticsViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
        _factory.Data.Accounts.Add(new Account
        {
            Id = 1,
            Name = "Карта",
            Type = AccountType.Debit,
            InitialBalance = 500m
        });
        _factory.Data.Categories.Add(new Category
        {
            Id = 10,
            Name = "Питание",
            Kind = CategoryKind.Expense,
            Color = "#2F5FD0"
        });
    }

    [Fact]
    public async Task Title_IsAnalytics()
    {
        var analytics = await CreateAsync();

        Assert.Equal("Аналитика", analytics.Title);
        Assert.Same(_period, analytics.Period);
    }

    [Fact]
    public async Task Load_ShowsIncomeExpensesAndBalanceOfPeriod()
    {
        AddTransaction(TransactionType.Income, 1500m, new DateOnly(2026, 11, 5));
        AddTransaction(TransactionType.Expense, 400m, new DateOnly(2026, 11, 7));

        var report = (await CreateAsync()).Report;

        Assert.Equal(1500m, report.Income);
        Assert.Equal(400m, report.Expenses);
        Assert.Equal(1100m, report.Balance);
        Assert.True(report.HasIncomeExpenseData);
        Assert.True(report.HasExpenses);
    }

    [Fact]
    public async Task Load_NoOperations_HasNoChartData()
    {
        var report = (await CreateAsync()).Report;

        Assert.False(report.HasIncomeExpenseData);
        Assert.False(report.HasExpenses);
        Assert.False(report.HasForecast);
        Assert.Equal(0m, report.Income);
    }

    [Fact]
    public async Task QuarterPeriod_SumsAllMonthsOfQuarterOnly()
    {
        AddTransaction(TransactionType.Income, 1000m, new DateOnly(2026, 10, 10));
        AddTransaction(TransactionType.Income, 500m, new DateOnly(2026, 11, 5));
        AddTransaction(TransactionType.Income, 700m, new DateOnly(2026, 9, 20)); // прошлый квартал
        var analytics = await CreateAsync();

        _period.SelectKindCommand.Execute(PeriodKind.Quarter);
        await Settle(analytics);

        Assert.Equal(1500m, analytics.Report.Income);
    }

    [Fact]
    public async Task Load_ExpenseGrowth_ShowsTrendTextAndCategories()
    {
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 10, 10));
        AddTransaction(TransactionType.Expense, 300m, new DateOnly(2026, 11, 5));

        var report = (await CreateAsync()).Report;

        Assert.Equal(50m, report.ExpensesChangePercent);
        Assert.Equal("+50,0\u00A0% к прошлому месяцу", report.ExpensesTrendText);
        var category = Assert.Single(report.ExpenseCategories);
        Assert.Equal("Питание", category.Name);
        Assert.Equal(300m, category.Amount);
    }

    [Fact]
    public async Task Load_ShowsForecastWithStrategyName()
    {
        AddTransaction(TransactionType.Expense, 300m, new DateOnly(2026, 8, 15));
        AddTransaction(TransactionType.Expense, 600m, new DateOnly(2026, 9, 15));
        AddTransaction(TransactionType.Expense, 900m, new DateOnly(2026, 10, 15));

        var report = (await CreateAsync()).Report;

        Assert.True(report.HasForecast);
        Assert.Equal(600m, report.ForecastTotal);
        Assert.Equal("на декабрь 2026 · Среднее за 3 месяца", report.ForecastCaption);
        Assert.Equal("Питание", Assert.Single(report.ForecastItems).Name);
    }

    [Fact]
    public async Task Load_BuildsNetWorthChart()
    {
        var report = (await CreateAsync()).Report;

        Assert.Equal(["Капитал", "Тренд"], report.NetWorthChart.Series.Select(s => s.Name));
        Assert.True(report.HasNetWorthData);
    }

    [Fact]
    public async Task PeriodChanged_ReloadsForNewPeriod()
    {
        AddTransaction(TransactionType.Income, 1000m, new DateOnly(2026, 10, 10));
        AddTransaction(TransactionType.Income, 500m, new DateOnly(2026, 11, 5));
        var analytics = await CreateAsync();
        Assert.Equal(500m, analytics.Report.Income);

        _period.PreviousCommand.Execute(null); // октябрь
        await Settle(analytics);

        Assert.Equal(1000m, analytics.Report.Income);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var analytics = await CreateAsync();
        Assert.Equal(0m, analytics.Report.Income);

        AddTransaction(TransactionType.Income, 100m, new DateOnly(2026, 11, 5));
        _messenger.Send(new TransactionsChanged());
        await Settle(analytics);

        Assert.Equal(100m, analytics.Report.Income);
    }

    private async Task<AnalyticsViewModel> CreateAsync()
    {
        var analytics = new AnalyticsViewModel(
            new AnalyticsService(_factory),
            new NetWorthService(_factory),
            new ForecastService(_factory, new AverageForecastStrategy()),
            new AverageForecastStrategy(),
            _period,
            new FixedClock(),
            _messenger);
        await Settle(analytics);
        return analytics;
    }

    private static Task Settle(AnalyticsViewModel analytics)
        => analytics.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddTransaction(TransactionType type, decimal amount, DateOnly date)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = type,
            Amount = amount,
            AccountId = 1,
            CategoryId = 10
        });
    }
}