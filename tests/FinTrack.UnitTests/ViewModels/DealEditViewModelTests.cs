using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class DealEditViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    public DealEditViewModelTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Брокерский", Type = AccountType.Debit, InitialBalance = 10_000m },
            new Account { Id = 2, Name = "Вклад", Type = AccountType.Deposit, InitialBalance = 5_000m },
            new Account { Id = 3, Name = "Старый", Type = AccountType.Debit, IsArchived = true }
        ]);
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

    private static PositionSummary Summary(decimal quantity = 0m)
        => new(1, 1, "Сбербанк", InstrumentType.Stock, quantity, 0m, 0m, 100m, 0m, 0m, null, false);

    private async Task<DealEditViewModel> CreateAsync(DealType type = DealType.Buy, decimal held = 0m)
    {
        var viewModel = new DealEditViewModel(
            new DealService(_factory, _messenger),
            new AccountService(_factory, _messenger),
            new FixedClock(Today));

        await viewModel.LoadOptionsCommand.ExecuteAsync(null);
        viewModel.Start(Summary(held), type);
        return viewModel;
    }

    [Fact]
    public async Task Start_Buy_FillsDefaults()
    {
        var viewModel = await CreateAsync();

        Assert.True(viewModel.IsBuy);
        Assert.Equal("Сбербанк", viewModel.PositionName);
        Assert.Equal("100", viewModel.PriceText);
        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), viewModel.Date);
        Assert.Equal("Покупка: Сбербанк", viewModel.Title);
    }

    [Fact]
    public async Task Start_Sell_ShowsSellModeAndHeldQuantity()
    {
        var viewModel = await CreateAsync(DealType.Sell, held: 10m);

        Assert.True(viewModel.IsSell);
        Assert.Equal("Продажа: Сбербанк", viewModel.Title);
        Assert.Equal("В позиции сейчас: 10", viewModel.HeldText);
    }

    [Fact]
    public async Task AccountOptions_ExcludeArchivedAccounts()
    {
        var viewModel = await CreateAsync();

        Assert.Equal([1, 2], viewModel.AccountOptions.Select(a => a.Id).Order().ToArray());
    }

    [Fact]
    public async Task TotalText_IsQuantityTimesPrice()
    {
        var viewModel = await CreateAsync();

        viewModel.QuantityText = "5";
        viewModel.PriceText = "100";

        Assert.Equal(MoneyConverter.FormatMoney(500m), viewModel.TotalText);
    }

    [Fact]
    public async Task TotalText_InvalidNumbers_IsEmpty()
    {
        var viewModel = await CreateAsync();

        viewModel.QuantityText = "abc";

        Assert.Equal(string.Empty, viewModel.TotalText);
    }

    [Fact]
    public async Task Save_Buy_CreatesDealAndCloses()
    {
        var viewModel = await CreateAsync();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.AccountId = 1;
        viewModel.QuantityText = "5";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var deal = Assert.Single(_factory.Data.Deals);
        Assert.Equal(DealType.Buy, deal.Type);
        Assert.Equal(5m, deal.Quantity);
        Assert.Equal(100m, deal.Price);
        Assert.Equal(1, deal.AccountId);
        Assert.Equal(Today, deal.Date);
        Assert.True(closed);
    }

    [Fact]
    public async Task Save_SellMoreThanHeld_ShowsErrorAndStaysOpen()
    {
        _factory.Data.Deals.Add(new Deal
        {
            Id = 1,
            PositionId = 1,
            AccountId = 1,
            Date = Today,
            Type = DealType.Buy,
            Quantity = 10m,
            Price = 100m
        });
        var viewModel = await CreateAsync(DealType.Sell, held: 10m);
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.AccountId = 1;
        viewModel.QuantityText = "11";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Single(_factory.Data.Deals);
        Assert.Null(closed);
    }

    [Fact]
    public async Task Save_WithoutAccount_ShowsError()
    {
        var viewModel = await CreateAsync();

        viewModel.QuantityText = "5";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Выберите счёт расчётов.", viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Deals);
    }

    [Fact]
    public async Task Save_QuantityIsNotANumber_ShowsError()
    {
        var viewModel = await CreateAsync();

        viewModel.AccountId = 1;
        viewModel.QuantityText = "abc";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Deals);
    }

    [Fact]
    public async Task SwitchingToSell_ChangesTypeAndTitle()
    {
        var viewModel = await CreateAsync();

        viewModel.IsSell = true;

        Assert.Equal(DealType.Sell, viewModel.Type);
        Assert.Equal("Продажа: Сбербанк", viewModel.Title);
    }
}