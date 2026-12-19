using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class InvestmentsWidgetViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    public InvestmentsWidgetViewModelTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Брокерский", Type = AccountType.Debit, InitialBalance = 100_000m });
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
    }

    private void AddPosition(int id, decimal price, int portfolioId = 1)
        => _factory.Data.Positions.Add(new Position
        {
            Id = id,
            PortfolioId = portfolioId,
            Name = $"Позиция {id}",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = price
        });

    private void AddBuy(int id, int positionId, decimal quantity, decimal price)
        => _factory.Data.Deals.Add(new Deal
        {
            Id = id,
            PositionId = positionId,
            AccountId = 1,
            Date = Today,
            Type = DealType.Buy,
            Quantity = quantity,
            Price = price
        });

    private InvestmentsWidgetViewModel Create()
        => new(new PortfolioService(_factory, _messenger), _messenger);

    [Fact]
    public async Task Load_ShowsValueInvestedAndProfit()
    {
        AddPosition(1, price: 125m);
        AddBuy(1, 1, 10m, 100m);

        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);

        Assert.True(widget.HasData);
        Assert.False(widget.HasNoData);
        Assert.Equal(MoneyConverter.FormatMoney(1250m), widget.ValueText);
        Assert.Equal(MoneyConverter.FormatMoney(1000m), widget.InvestedText);
        Assert.Equal($"{TextFormats.SignedMoney(250m)} ({TextFormats.Percent(25m)})", widget.ProfitText);
        Assert.True(widget.IsProfit);
        Assert.False(widget.IsLoss);
    }

    [Fact]
    public async Task Load_PriceBelowAverage_IsLoss()
    {
        AddPosition(1, price: 80m);
        AddBuy(1, 1, 10m, 100m);

        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);

        Assert.True(widget.IsLoss);
        Assert.False(widget.IsProfit);
    }

    [Fact]
    public async Task Load_NoInvestments_HasNoData()
    {
        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);

        Assert.False(widget.HasData);
        Assert.True(widget.HasNoData);
        Assert.Equal("—", widget.ProfitText);
    }

    [Fact]
    public async Task Load_SumsSeveralPortfolios()
    {
        _factory.Data.Portfolios.Add(new Portfolio { Id = 2, Name = "Крипта" });
        AddPosition(1, price: 125m, portfolioId: 1);
        AddBuy(1, 1, 10m, 100m);
        AddPosition(2, price: 300m, portfolioId: 2);
        AddBuy(2, 2, 5m, 200m);

        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);

        // 1250 + 1500 стоимость; 1000 + 1000 вложено
        Assert.Equal(MoneyConverter.FormatMoney(2750m), widget.ValueText);
        Assert.Equal(MoneyConverter.FormatMoney(2000m), widget.InvestedText);
    }

    [Fact]
    public async Task Load_IgnoresArchivedPortfolios()
    {
        _factory.Data.Portfolios.Add(new Portfolio { Id = 3, Name = "Архив", IsArchived = true });
        AddPosition(1, price: 125m, portfolioId: 3);
        AddBuy(1, 1, 10m, 100m);

        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);

        Assert.False(widget.HasData);
    }

    [Fact]
    public async Task NewDeal_ReloadsWidget()
    {
        AddPosition(1, price: 125m);

        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);
        Assert.False(widget.HasData);

        await new DealService(_factory, _messenger).CreateAsync(
            new CreateDealRequest(1, 1, Today, DealType.Buy, 10m, 100m));

        Assert.True(widget.HasData);
        Assert.Equal(MoneyConverter.FormatMoney(1250m), widget.ValueText);
    }
}