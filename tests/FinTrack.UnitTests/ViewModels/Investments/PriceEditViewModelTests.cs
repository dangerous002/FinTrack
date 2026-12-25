using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class PriceEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    public PriceEditViewModelTests()
    {
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Основной" });
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Сбербанк",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 100m
        });
    }

    private PriceEditViewModel CreateLoaded()
    {
        var viewModel = new PriceEditViewModel(new PortfolioService(_factory, _messenger));
        viewModel.Load(new PositionSummary(1, 1, "Сбербанк", InstrumentType.Stock, 0m, 0m, 0m, 100m, 0m, 0m, null, false));
        return viewModel;
    }

    [Fact]
    public void Load_ShowsPositionNameAndCurrentPrice()
    {
        var viewModel = CreateLoaded();

        Assert.Equal("Сбербанк", viewModel.PositionName);
        Assert.Equal("100", viewModel.PriceText);
    }

    [Fact]
    public async Task Save_NewPrice_UpdatesPositionAndCloses()
    {
        var viewModel = CreateLoaded();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.PriceText = "180,5";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(180.5m, _factory.Data.Positions.Single().CurrentPrice);
        Assert.True(closed);
    }

    [Fact]
    public async Task Save_ZeroPrice_ShowsRuleErrorAndKeepsOldPrice()
    {
        var viewModel = CreateLoaded();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.PriceText = "0";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Equal(100m, _factory.Data.Positions.Single().CurrentPrice);
        Assert.Null(closed);
    }
}