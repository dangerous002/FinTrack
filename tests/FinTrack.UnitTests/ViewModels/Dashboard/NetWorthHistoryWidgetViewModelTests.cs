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
public class NetWorthHistoryWidgetViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock): выбран ноябрь, окно июнь — ноябрь.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly PeriodSelectorViewModel _period;

    public NetWorthHistoryWidgetViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
    }

    [Fact]
    public async Task Load_BuildsCapitalAndTrendOverSixMonths()
    {
        AddAccount(500m);

        var widget = await CreateWidgetAsync();

        Assert.Equal(["Капитал", "Тренд"], widget.Series.Select(s => s.Name));
        Assert.Equal(["июн", "июл", "авг", "сен", "окт", "ноя"], widget.XAxes.Single().Labels!);
        Assert.Equal(500d, ((LineSeries<double>)widget.Series[0]).Values!.Last());
        Assert.True(widget.HasData);
    }

    [Fact]
    public async Task Load_NoAccounts_HasNoData()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
    }

    [Fact]
    public async Task PeriodChanged_MovesTheMonthWindow()
    {
        AddAccount(500m);
        var widget = await CreateWidgetAsync();

        _period.PreviousCommand.Execute(null); // октябрь: окно май — октябрь
        await Settle(widget);

        Assert.Equal(["май", "июн", "июл", "авг", "сен", "окт"], widget.XAxes.Single().Labels!);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        AddAccount(500m);
        var widget = await CreateWidgetAsync();

        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 11, 5),
            Type = TransactionType.Expense,
            Amount = 200m,
            AccountId = 1,
            CategoryId = 10
        });
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.Equal(300d, ((LineSeries<double>)widget.Series[0]).Values!.Last());
    }

    private async Task<NetWorthHistoryWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new NetWorthHistoryWidgetViewModel(
            new NetWorthService(_factory), _period, new FixedClock(), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(NetWorthHistoryWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddAccount(decimal initialBalance)
    {
        _factory.Data.Accounts.Add(new Account
        {
            Id = 1,
            Name = "Карта",
            Type = AccountType.Debit,
            InitialBalance = initialBalance
        });
    }
}