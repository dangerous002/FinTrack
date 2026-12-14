using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.ViewModels.Dashboard;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

[Collection("LiveCharts")]
public class IncomeExpenseWidgetViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock): выбран ноябрь 2026, окно июнь — ноябрь.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly PeriodSelectorViewModel _period;
    private int _nextId = 1;

    public IncomeExpenseWidgetViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
    }

    [Fact]
    public async Task Load_BuildsSeriesAndSixMonthLabelsEndingWithSelectedMonth()
    {
        AddTransaction(TransactionType.Income, 1500m, new DateOnly(2026, 11, 5));
        AddTransaction(TransactionType.Expense, 400m, new DateOnly(2026, 11, 7));

        var widget = await CreateWidgetAsync();

        Assert.Equal(["Доходы", "Расходы", "Тренд доходов"], widget.Series.Select(s => s.Name));
        Assert.Equal(["июн", "июл", "авг", "сен", "окт", "ноя"], widget.XAxes.Single().Labels!);
        Assert.Equal(1500d, ((ColumnSeries<double>)widget.Series[0]).Values!.Last());
        Assert.Equal(400d, ((ColumnSeries<double>)widget.Series[1]).Values!.Last());
        Assert.True(widget.HasData);
    }

    [Fact]
    public async Task Load_NoOperations_HasNoData()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
        Assert.Equal(3, widget.Series.Length);
    }

    [Fact]
    public async Task PeriodChanged_MovesTheMonthWindow()
    {
        var widget = await CreateWidgetAsync();

        _period.PreviousCommand.Execute(null); // октябрь: окно май — октябрь
        await Settle(widget);

        Assert.Equal(["май", "июн", "июл", "авг", "сен", "окт"], widget.XAxes.Single().Labels!);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.False(widget.HasData);

        AddTransaction(TransactionType.Income, 100m, new DateOnly(2026, 11, 5));
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.True(widget.HasData);
        Assert.Equal(100d, ((ColumnSeries<double>)widget.Series[0]).Values!.Last());
    }

    private async Task<IncomeExpenseWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new IncomeExpenseWidgetViewModel(
            new AnalyticsService(_factory), _period, _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(IncomeExpenseWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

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