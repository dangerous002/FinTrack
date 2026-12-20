using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Forecasting;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class ForecastWidgetViewModelTests
{
    // «Сегодня» 20.11.2026: завершённые месяцы — до октября включительно, прогноз на декабрь.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private int _nextId = 1;

    public ForecastWidgetViewModelTests()
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = 10,
            Name = "Питание",
            Kind = CategoryKind.Expense,
            Color = "#2F5FD0"
        });
    }

    [Fact]
    public async Task Load_ShowsAverageOfLastThreeMonths()
    {
        AddExpense(300m, new DateOnly(2026, 8, 15));
        AddExpense(600m, new DateOnly(2026, 9, 15));
        AddExpense(900m, new DateOnly(2026, 10, 15));

        var widget = await CreateWidgetAsync();

        Assert.True(widget.HasData);
        Assert.Equal(600m, widget.Total);
        Assert.Equal("на декабрь 2026", widget.MonthText);
        var item = Assert.Single(widget.Items);
        Assert.Equal("Питание", item.Name);
        Assert.Equal(600m, item.Amount);
    }

    [Fact]
    public async Task Load_NoHistory_HasNoData()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
        Assert.Equal(0m, widget.Total);
        Assert.Empty(widget.Items);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.False(widget.HasData);

        AddExpense(300m, new DateOnly(2026, 10, 15));
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.True(widget.HasData);
        Assert.Equal(300m, widget.Total);
    }

    private async Task<ForecastWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new ForecastWidgetViewModel(
            new ForecastService(_factory, new AverageForecastStrategy()), new FixedClock(), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(ForecastWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddExpense(decimal amount, DateOnly date)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = TransactionType.Expense,
            Amount = amount,
            AccountId = 1,
            CategoryId = 10
        });
    }
}