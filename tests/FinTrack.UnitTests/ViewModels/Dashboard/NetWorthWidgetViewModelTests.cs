using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class NetWorthWidgetViewModelTests
{
    // «Сегодня» 20.11.2026 (FixedClock): выбран ноябрь 2026.
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly PeriodSelectorViewModel _period;
    private int _nextId = 1;

    public NetWorthWidgetViewModelTests()
    {
        _period = new PeriodSelectorViewModel(new FixedClock(), _messenger);
        _factory.Data.Accounts.Add(new Account
        {
            Id = 1,
            Name = "Карта",
            Type = AccountType.Debit,
            InitialBalance = 500m
        });
    }

    [Fact]
    public async Task Load_ShowsValueAndChangeToPreviousPeriod()
    {
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 11, 5));

        var widget = await CreateWidgetAsync();

        Assert.Equal(300m, widget.Value);
        Assert.Equal(-40m, widget.ChangePercent);
        Assert.Equal("\u2212200,00\u00A0₽", widget.ChangeAmountText);
        Assert.Equal("\u221240,0\u00A0% к прошлому месяцу", widget.TrendText);
    }

    [Fact]
    public async Task Load_PreviousValueIsZero_HasNoTrendText()
    {
        _factory.Data.Accounts.Single().InitialBalance = 0m;
        AddTransaction(TransactionType.Income, 100m, new DateOnly(2026, 11, 5));

        var widget = await CreateWidgetAsync();

        Assert.Equal(100m, widget.Value);
        Assert.Null(widget.ChangePercent);
        Assert.Equal(string.Empty, widget.TrendText);
    }

    [Fact]
    public async Task PeriodChanged_ReloadsForNewPeriod()
    {
        AddTransaction(TransactionType.Income, 500m, new DateOnly(2026, 10, 10));
        AddTransaction(TransactionType.Expense, 200m, new DateOnly(2026, 11, 5));
        var widget = await CreateWidgetAsync();
        Assert.Equal(800m, widget.Value);

        _period.PreviousCommand.Execute(null); // октябрь
        await Settle(widget);

        Assert.Equal(1000m, widget.Value);
        Assert.Equal("+100,0\u00A0% к прошлому месяцу", widget.TrendText);
    }

    [Fact]
    public async Task TransactionsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.Equal(500m, widget.Value);

        AddTransaction(TransactionType.Expense, 100m, new DateOnly(2026, 11, 6));
        _messenger.Send(new TransactionsChanged());
        await Settle(widget);

        Assert.Equal(400m, widget.Value);
    }

    [Fact]
    public async Task AccountsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();

        _factory.Data.Accounts.Add(new Account
        {
            Id = 2,
            Name = "Наличные",
            Type = AccountType.Debit,
            InitialBalance = 250m
        });
        _messenger.Send(new AccountsChanged());
        await Settle(widget);

        Assert.Equal(750m, widget.Value);
    }

    [Fact]
    public async Task Load_WithoutInvestments_BreakdownShowsOnlyAccounts()
    {
        var widget = await CreateWidgetAsync();

        Assert.Equal("Счета 500,00\u00A0₽", widget.BreakdownText);
    }

    [Fact]
    public async Task Load_WithInvestments_BreakdownShowsAccountsAndInvestments()
    {
        AddInvestment();

        var widget = await CreateWidgetAsync();

        // Карта 500 + брокерский (400 − покупка 200) = 700; портфель 2 × 150 = 300.
        Assert.Equal("Счета 700,00\u00A0₽ · Инвестиции 300,00\u00A0₽", widget.BreakdownText);
        Assert.Equal(1000m, widget.Value);
    }

    [Fact]
    public async Task InvestmentsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.Equal(500m, widget.Value);

        AddInvestment();
        _messenger.Send(new InvestmentsChanged());
        await Settle(widget);

        Assert.Equal(1000m, widget.Value);
    }

    [Fact]
    public async Task Load_WithAssets_BreakdownShowsAssets()
    {
        AddAsset();

        var widget = await CreateWidgetAsync();

        Assert.Equal("Счета 500,00\u00A0₽ · Имущество 750,00\u00A0₽", widget.BreakdownText);
        Assert.Equal(1250m, widget.Value);
    }

    [Fact]
    public async Task Load_WithInvestmentsAndAssets_BreakdownShowsAllParts()
    {
        AddInvestment();
        AddAsset();

        var widget = await CreateWidgetAsync();

        Assert.Equal(
            "Счета 700,00\u00A0₽ · Инвестиции 300,00\u00A0₽ · Имущество 750,00\u00A0₽",
            widget.BreakdownText);
        Assert.Equal(1750m, widget.Value);
    }

    [Fact]
    public async Task AssetsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.Equal(500m, widget.Value);

        AddAsset();
        _messenger.Send(new AssetsChanged());
        await Settle(widget);

        Assert.Equal(1250m, widget.Value);
    }

    private void AddAsset()
        => _factory.Data.Assets.Add(new Asset
        {
            Id = 1,
            Name = "Ноутбук",
            Group = AssetGroup.Electronics,
            PurchasePrice = 700m,
            ExtraCosts = 50m,
            Status = AssetStatus.InStock
        });
    private void AddInvestment()
    {
        _factory.Data.Accounts.Add(new Account
        {
            Id = 2,
            Name = "Брокерский",
            Type = AccountType.Debit,
            InitialBalance = 400m
        });
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Акция",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 150m
        });
        _factory.Data.Deals.Add(new Deal
        {
            Id = 1,
            PositionId = 1,
            AccountId = 2,
            Date = new DateOnly(2026, 11, 1),
            Type = DealType.Buy,
            Quantity = 2m,
            Price = 100m
        });
    }

    private async Task<NetWorthWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new NetWorthWidgetViewModel(
            new NetWorthService(_factory), _period, new FixedClock(), _messenger);
        await Settle(widget);
        return widget;
    }

    // Загрузка запускается из конструктора и из сообщений; ждём её завершения.
    private static Task Settle(NetWorthWidgetViewModel widget)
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