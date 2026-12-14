using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

[Collection("LiveCharts")]
public class ExpensesByCategoryWidgetViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock): выбран ноябрь 2026.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly PeriodSelectorViewModel _period;
    private int _nextId = 1;

    public ExpensesByCategoryWidgetViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
        AddCategory(10, "Питание", "#2F5FD0");
        AddCategory(12, "Транспорт", "#B87400");
    }

    [Fact]
    public async Task Load_ShowsTotalSeriesAndLegend()
    {
        AddExpense(10, 300m, new DateOnly(2026, 11, 5));
        AddExpense(12, 100m, new DateOnly(2026, 11, 6));

        var widget = await CreateWidgetAsync();

        Assert.Equal(400m, widget.Total);
        Assert.True(widget.HasData);
        Assert.Equal(2, widget.Series.Length);
        Assert.Equal(["Питание", "Транспорт"], widget.Legend.Select(c => c.Name));
    }

    [Fact]
    public async Task Load_ShowsChangeToPreviousPeriod()
    {
        AddExpense(10, 200m, new DateOnly(2026, 10, 15));
        AddExpense(10, 300m, new DateOnly(2026, 11, 15));

        var widget = await CreateWidgetAsync();

        Assert.Equal(50m, widget.ChangePercent);
        Assert.Equal("+50,0\u00A0% к прошлому месяцу", widget.TrendText);
    }

    [Fact]
    public async Task Load_NoExpenses_HasNoDataAndEmptyChart()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
        Assert.Empty(widget.Series);
        Assert.Empty(widget.Legend);
        Assert.Equal(string.Empty, widget.TrendText);
    }

    [Fact]
    public async Task Load_ManyCategories_LegendShowsSixLargestButChartShowsAll()
    {
        for (var i = 0; i < 8; i++)
        {
            var categoryId = 100 + i;
            AddCategory(categoryId, $"Категория {i}", "#2F5FD0");
            AddExpense(categoryId, 100m + i, new DateOnly(2026, 11, 5));
        }

        var widget = await CreateWidgetAsync();

        Assert.Equal(6, widget.Legend.Count);
        Assert.True(widget.Series.Length >= 8);
        Assert.Equal("Категория 7", widget.Legend[0].Name); // самая крупная — первой
    }

    [Fact]
    public async Task PeriodChanged_ReloadsForNewPeriod()
    {
        AddExpense(10, 200m, new DateOnly(2026, 10, 15));
        var widget = await CreateWidgetAsync();
        Assert.Equal(0m, widget.Total);

        _period.PreviousCommand.Execute(null); // октябрь
        await Settle(widget);

        Assert.Equal(200m, widget.Total);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();

        AddExpense(10, 50m, new DateOnly(2026, 11, 6));
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.Equal(50m, widget.Total);
    }

    [Fact]
    public async Task CategoriesChanged_ReloadsNamesAndColors()
    {
        AddExpense(10, 100m, new DateOnly(2026, 11, 5));
        var widget = await CreateWidgetAsync();

        _factory.Data.Categories.Single(c => c.Id == 10).Name = "Еда";
        _messenger.Send(new CategoriesChanged());
        await Settle(widget);

        Assert.Equal("Еда", Assert.Single(widget.Legend).Name);
    }

    private async Task<ExpensesByCategoryWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new ExpensesByCategoryWidgetViewModel(
            new AnalyticsService(_factory), _period, _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(ExpensesByCategoryWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddCategory(int id, string name, string color)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = CategoryKind.Expense,
            Color = color
        });
    }

    private void AddExpense(int categoryId, decimal amount, DateOnly date)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = TransactionType.Expense,
            Amount = amount,
            AccountId = 1,
            CategoryId = categoryId
        });
    }
}