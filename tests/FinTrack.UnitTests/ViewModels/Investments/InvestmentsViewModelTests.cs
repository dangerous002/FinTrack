using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class InvestmentsViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    public InvestmentsViewModelTests()
    {
        _factory.Data.Portfolios.AddRange(
        [
            new Portfolio { Id = 1, Name = "Акции" },
            new Portfolio { Id = 2, Name = "Крипта" },
            new Portfolio { Id = 3, Name = "Архив", IsArchived = true }
        ]);

        _factory.Data.Positions.AddRange(
        [
            new Position { Id = 1, PortfolioId = 1, Name = "Сбербанк", InstrumentType = InstrumentType.Stock, CurrentPrice = 125m },
            new Position { Id = 2, PortfolioId = 1, Name = "Старая", InstrumentType = InstrumentType.Stock, CurrentPrice = 50m }
        ]);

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
    }

    private InvestmentsViewModel Create()
        => new(new PortfolioService(_factory, _messenger), _dialogs, _messenger);

    private static PositionRowItem Row(InvestmentsViewModel viewModel, string name)
        => viewModel.Portfolios.Single(p => p.Id == 1).Positions.Single(p => p.Name == name);

    [Fact]
    public async Task Load_ShowsActivePortfoliosWithTotals()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Акции", "Крипта"], viewModel.Portfolios.Select(p => p.Name).ToArray());
        Assert.Equal(MoneyConverter.FormatMoney(1250m), viewModel.TotalValueText);
        Assert.Equal(MoneyConverter.FormatMoney(1000m), viewModel.TotalInvestedText);
        Assert.Equal($"{TextFormats.SignedMoney(250m)} ({TextFormats.Percent(25m)})", viewModel.TotalProfitText);
        Assert.True(viewModel.IsProfit);
        Assert.False(viewModel.IsLoss);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task Load_PositionRowsHaveTextsAndFlags()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        var held = Row(viewModel, "Сбербанк");
        Assert.Equal("Акция", held.TypeName);
        Assert.Equal("10", held.QuantityText);
        Assert.True(held.HasHoldings);
        Assert.True(held.IsProfit);

        var empty = Row(viewModel, "Старая");
        Assert.False(empty.HasHoldings);
        Assert.Equal("—", empty.ProfitText);
    }

    [Fact]
    public async Task ShowArchived_IncludesArchivedPortfolios()
    {
        var viewModel = Create();

        viewModel.ShowArchived = true;
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(3, viewModel.Portfolios.Count);
    }

    [Fact]
    public async Task NoPortfolios_IsEmptyAndTotalsAreDashed()
    {
        _factory.Data.Portfolios.Clear();
        _factory.Data.Positions.Clear();
        _factory.Data.Deals.Clear();

        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsEmpty);
        Assert.Equal("—", viewModel.TotalProfitText);
    }

    [Fact]
    public async Task InvestmentsChanged_ReloadsTable()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(2, viewModel.Portfolios.Count);

        await new PortfolioService(_factory, _messenger).CreatePortfolioAsync(new CreatePortfolioRequest("Металлы"));

        Assert.Equal(3, viewModel.Portfolios.Count);
    }

    [Fact]
    public async Task AddPortfolioCommand_OpensPortfolioForm()
    {
        var viewModel = Create();

        await viewModel.AddPortfolioCommand.ExecuteAsync(null);

        Assert.Equal(typeof(PortfolioEditViewModel), Assert.Single(_dialogs.ShownDialogs));
    }

    [Fact]
    public async Task PositionCommands_OpenTheirForms()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        var portfolio = viewModel.Portfolios.Single(p => p.Id == 1);
        var position = Row(viewModel, "Сбербанк");

        await viewModel.AddPositionCommand.ExecuteAsync(portfolio);
        await viewModel.EditPositionCommand.ExecuteAsync(position);
        await viewModel.SetPriceCommand.ExecuteAsync(position);
        await viewModel.BuyCommand.ExecuteAsync(position);
        await viewModel.SellCommand.ExecuteAsync(position);

        Assert.Equal(
            [
                typeof(PositionEditViewModel),
                typeof(PositionEditViewModel),
                typeof(PriceEditViewModel),
                typeof(DealEditViewModel),
                typeof(DealEditViewModel)
            ],
            _dialogs.ShownDialogs);
    }

    [Fact]
    public async Task ArchivePosition_SoldOut_ArchivesAfterConfirmation()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.ArchivePositionCommand.ExecuteAsync(Row(viewModel, "Старая"));

        Assert.Single(_dialogs.ConfirmMessages);
        Assert.True(_factory.Data.Positions.Single(p => p.Id == 2).IsArchived);
        // Архивная позиция исчезла из таблицы после перезагрузки.
        Assert.Single(viewModel.Portfolios.Single(p => p.Id == 1).Positions);
    }

    [Fact]
    public async Task ArchivePosition_NotConfirmed_DoesNothing()
    {
        _dialogs.ConfirmResult = false;
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.ArchivePositionCommand.ExecuteAsync(Row(viewModel, "Старая"));

        Assert.False(_factory.Data.Positions.Single(p => p.Id == 2).IsArchived);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public async Task ArchivePosition_WithHoldings_ShowsRuleError()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.ArchivePositionCommand.ExecuteAsync(Row(viewModel, "Сбербанк"));

        Assert.Single(_dialogs.Errors);
        Assert.False(_factory.Data.Positions.Single(p => p.Id == 1).IsArchived);
    }

    [Fact]
    public async Task DeletePortfolio_WithPositions_ShowsRuleError()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.DeletePortfolioCommand.ExecuteAsync(viewModel.Portfolios.Single(p => p.Id == 1));

        Assert.Single(_dialogs.Errors);
        Assert.Contains(_factory.Data.Portfolios, p => p.Id == 1);
    }

    [Fact]
    public async Task DeletePortfolio_Empty_RemovesItFromTable()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.DeletePortfolioCommand.ExecuteAsync(viewModel.Portfolios.Single(p => p.Id == 2));

        Assert.DoesNotContain(viewModel.Portfolios, p => p.Id == 2);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public async Task DeletePosition_WithDeals_ShowsRuleError()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.DeletePositionCommand.ExecuteAsync(Row(viewModel, "Сбербанк"));

        Assert.Single(_dialogs.Errors);
        Assert.Contains(_factory.Data.Positions, p => p.Id == 1);
    }

    [Fact]
    public async Task Commands_WithNullParameter_DoNothing()
    {
        var viewModel = Create();

        await viewModel.EditPortfolioCommand.ExecuteAsync(null);
        await viewModel.BuyCommand.ExecuteAsync(null);
        await viewModel.DeletePositionCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.ShownDialogs);
        Assert.Empty(_dialogs.ConfirmMessages);
    }
}