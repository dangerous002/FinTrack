using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class PositionEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    public PositionEditViewModelTests()
    {
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Основной" });
    }

    private PositionEditViewModel Create() => new(new PortfolioService(_factory, _messenger));

    [Fact]
    public async Task Save_NewPosition_CreatesItWithChosenTypeAndPrice()
    {
        var viewModel = Create();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.ForPortfolio(1);
        viewModel.Name = "Bitcoin";
        viewModel.IsCrypto = true;
        viewModel.PriceText = "4 000 000,5";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var position = Assert.Single(_factory.Data.Positions);
        Assert.Equal("Bitcoin", position.Name);
        Assert.Equal(InstrumentType.Crypto, position.InstrumentType);
        Assert.Equal(4_000_000.5m, position.CurrentPrice);
        Assert.Equal(1, position.PortfolioId);
        Assert.True(closed);
    }

    [Fact]
    public void NewPosition_DefaultsToStock()
    {
        var viewModel = Create();

        Assert.True(viewModel.IsStock);
        Assert.True(viewModel.IsNew);
        Assert.True(viewModel.IsTypeEditable);
        Assert.Equal("Новая позиция", viewModel.Title);
    }

    [Fact]
    public async Task Save_PriceIsNotANumber_ShowsErrorAndStaysOpen()
    {
        var viewModel = Create();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.ForPortfolio(1);
        viewModel.Name = "Сбербанк";
        viewModel.PriceText = "abc";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Positions);
        Assert.Null(closed);
    }

    [Fact]
    public async Task Save_ExistingPosition_ChangesNameButNotTypeOrPrice()
    {
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Сбербанк",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 250m
        });
        var viewModel = Create();

        viewModel.Load(new PositionSummary(1, 1, "Сбербанк", InstrumentType.Stock, 0m, 0m, 0m, 250m, 0m, 0m, null, false));
        viewModel.Name = "Сбер";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var position = Assert.Single(_factory.Data.Positions);
        Assert.Equal("Сбер", position.Name);
        Assert.Equal(250m, position.CurrentPrice);
        Assert.False(viewModel.IsTypeEditable);
        Assert.False(viewModel.IsNew);
        Assert.Equal("Изменение позиции", viewModel.Title);
    }
}