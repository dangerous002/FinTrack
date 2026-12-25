using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Forecasting;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels;

// Виджеты создают диаграммы LiveCharts, а их инициализация не потокобезопасна.
[Collection("LiveCharts")]
public class DashboardViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly PeriodSelectorViewModel _period;

    public DashboardViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
    }

    [Fact]
    public void Title_IsDashboardName()
    {
        Assert.Equal("Главная", CreateDashboard().Title);
    }

    [Fact]
    public void Period_IsTheSharedPeriodSelector()
    {
        var dashboard = CreateDashboard();

        Assert.Same(_period, dashboard.Period);
    }

    [Fact]
    public async Task Widgets_LoadDataOnCreation()
    {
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
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 11, 5),
            Type = TransactionType.Expense,
            Amount = 200m,
            AccountId = 1,
            CategoryId = 10
        });

        var dashboard = CreateDashboard();
        await Task.WhenAll(
            Settle(dashboard.NetWorth.LoadCommand),
            Settle(dashboard.Expenses.LoadCommand),
            Settle(dashboard.IncomeExpense.LoadCommand),
            Settle(dashboard.Accounts.LoadCommand),
            Settle(dashboard.RecentTransactions.LoadCommand));

        Assert.Equal(300m, dashboard.NetWorth.Value);
        Assert.Equal(200m, dashboard.Expenses.Total);
        Assert.True(dashboard.IncomeExpense.HasData);
        Assert.Equal(300m, dashboard.Accounts.Total);
        Assert.Single(dashboard.RecentTransactions.Items);
    }

    [Fact]
    public async Task AddTransactionCommand_OpensTransactionForm()
    {
        var dashboard = CreateDashboard();

        await dashboard.AddTransactionCommand.ExecuteAsync(null);

        Assert.Equal([typeof(TransactionEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public async Task Investments_LoadDataOnCreation()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Брокерский", Type = AccountType.Debit, InitialBalance = 5_000m });
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Акция",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 125m
        });
        _factory.Data.Deals.Add(new Deal
        {
            Id = 1,
            PositionId = 1,
            AccountId = 1,
            Date = new DateOnly(2026, 11, 1),
            Type = DealType.Buy,
            Quantity = 10m,
            Price = 100m
        });

        var dashboard = CreateDashboard();
        await Settle(dashboard.Investments.LoadCommand);

        Assert.True(dashboard.Investments.HasData);
        Assert.True(dashboard.Investments.IsProfit);
    }

    [Fact]
    public async Task HistoryForecastAndGoalsWidgets_LoadDataOnCreation()
    {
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
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 10, 10),
            Type = TransactionType.Expense,
            Amount = 300m,
            AccountId = 1,
            CategoryId = 10
        });

        var dashboard = CreateDashboard();
        await Task.WhenAll(
            Settle(dashboard.NetWorthHistory.LoadCommand),
            Settle(dashboard.Forecast.LoadCommand),
            Settle(dashboard.Goals.LoadCommand));

        Assert.True(dashboard.NetWorthHistory.HasData);
        Assert.True(dashboard.Forecast.HasData);
        Assert.Equal(300m, dashboard.Forecast.Total);
        Assert.False(dashboard.Goals.HasData);
    }

    private DashboardViewModel CreateDashboard()
    {
        var clock = new FixedClock();
        return new DashboardViewModel(
            _period,
            new NetWorthWidgetViewModel(new NetWorthService(_factory), _period, clock, _messenger),
            new ExpensesByCategoryWidgetViewModel(new AnalyticsService(_factory), _period, _messenger),
            new IncomeExpenseWidgetViewModel(new AnalyticsService(_factory), _period, _messenger),
            new AccountsWidgetViewModel(new AccountService(_factory, _messenger), _messenger),
            new RecentTransactionsWidgetViewModel(new TransactionService(_factory, _messenger), clock, _messenger),
            new InvestmentsWidgetViewModel(new PortfolioService(_factory, _messenger), _messenger),
            new NetWorthHistoryWidgetViewModel(new NetWorthService(_factory), _period, clock, _messenger),
            new ForecastWidgetViewModel(new ForecastService(_factory, new AverageForecastStrategy()), clock, _messenger),
            new GoalsWidgetViewModel(new GoalService(_factory, _messenger), clock, _messenger),
            _dialogs,
            new AssetsWidgetViewModel(new AssetService(_factory, _messenger), _messenger));
    }

    private static Task Settle(IAsyncRelayCommand command)
        => command.ExecutionTask ?? Task.CompletedTask;
}