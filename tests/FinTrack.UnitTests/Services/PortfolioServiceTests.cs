using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

public class PortfolioServiceTests
{
    private sealed class MessageLog
    {
        public int Investments { get; set; }
    }

    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly MessageLog _log = new();
    private readonly PortfolioService _service;

    public PortfolioServiceTests()
    {
        _factory.Data.Portfolios.AddRange(
        [
            new Portfolio { Id = 1, Name = "Акции" },
            new Portfolio { Id = 2, Name = "Крипта" },
            new Portfolio { Id = 3, Name = "Архив", IsArchived = true }
        ]);

        _messenger.Register<MessageLog, InvestmentsChanged>(_log, static (r, _) => r.Investments++);

        _service = new PortfolioService(_factory, _messenger);
    }

    private void AddPosition(int id, int portfolioId, string name, decimal price, bool archived = false)
        => _factory.Data.Positions.Add(new Position
        {
            Id = id,
            PortfolioId = portfolioId,
            Name = name,
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = price,
            IsArchived = archived
        });

    private void AddDeal(int id, int positionId, DealType type, decimal quantity, decimal price)
        => _factory.Data.Deals.Add(new Deal
        {
            Id = id,
            PositionId = positionId,
            AccountId = 1,
            Date = Today,
            Type = type,
            Quantity = quantity,
            Price = price
        });

    // ---------- Сводка (правило 9) ----------

    [Fact]
    public async Task GetSummariesAsync_CalculatesPositionAndPortfolioTotals()
    {
        AddPosition(1, 1, "Сбербанк", price: 125m);
        AddDeal(1, 1, DealType.Buy, 10m, 100m);

        AddPosition(2, 1, "Газпром", price: 125m);
        AddDeal(2, 2, DealType.Buy, 20m, 100m);
        AddDeal(3, 2, DealType.Sell, 10m, 120m);

        var summaries = await _service.GetSummariesAsync(includeArchived: false);

        var portfolio = summaries.Single(p => p.Id == 1);

        var first = portfolio.Positions.Single(p => p.Id == 1);
        Assert.Equal(10m, first.Quantity);
        Assert.Equal(100m, first.AveragePrice);
        Assert.Equal(1000m, first.Invested);
        Assert.Equal(1250m, first.Value);
        Assert.Equal(250m, first.Profit);
        Assert.Equal(25m, first.ProfitPercent);

        // Продажа не меняет среднюю цену: осталось 10 бумаг по 100.
        var second = portfolio.Positions.Single(p => p.Id == 2);
        Assert.Equal(10m, second.Quantity);
        Assert.Equal(100m, second.AveragePrice);
        Assert.Equal(1000m, second.Invested);
        Assert.Equal(1250m, second.Value);

        Assert.Equal(2000m, portfolio.Invested);
        Assert.Equal(2500m, portfolio.Value);
        Assert.Equal(500m, portfolio.Profit);
        Assert.Equal(25m, portfolio.ProfitPercent);
    }

    [Fact]
    public async Task GetSummariesAsync_EmptyPortfolio_HasZeroTotalsAndNoPercent()
    {
        var summaries = await _service.GetSummariesAsync(includeArchived: false);

        var empty = summaries.Single(p => p.Id == 2);
        Assert.Empty(empty.Positions);
        Assert.Equal(0m, empty.Invested);
        Assert.Equal(0m, empty.Value);
        Assert.Equal(0m, empty.Profit);
        Assert.Null(empty.ProfitPercent);
    }

    [Fact]
    public async Task GetSummariesAsync_HidesArchivedUnlessAsked()
    {
        var active = await _service.GetSummariesAsync(includeArchived: false);
        var all = await _service.GetSummariesAsync(includeArchived: true);

        Assert.Equal(2, active.Count);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task GetSummariesAsync_HidesArchivedPositionsUnlessAsked()
    {
        AddPosition(1, 1, "Живая", price: 100m);
        AddPosition(2, 1, "Старая", price: 100m, archived: true);

        var active = await _service.GetSummariesAsync(includeArchived: false);
        var all = await _service.GetSummariesAsync(includeArchived: true);

        Assert.Single(active.Single(p => p.Id == 1).Positions);
        Assert.Equal(2, all.Single(p => p.Id == 1).Positions.Count);
    }

    // ---------- Портфели ----------

    [Fact]
    public async Task CreatePortfolioAsync_SavesTrimmedNameAndSendsMessage()
    {
        var summary = await _service.CreatePortfolioAsync(new CreatePortfolioRequest("  Металлы "));

        Assert.Equal("Металлы", summary.Name);
        Assert.Contains(_factory.Data.Portfolios, p => p.Name == "Металлы");
        Assert.Equal(1, _log.Investments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreatePortfolioAsync_EmptyName_Throws(string name)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreatePortfolioAsync(new CreatePortfolioRequest(name)));

        Assert.Equal(0, _log.Investments);
    }

    [Fact]
    public async Task CreatePortfolioAsync_SaveFails_SendsNoMessage()
    {
        _factory.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreatePortfolioAsync(new CreatePortfolioRequest("Металлы")));

        Assert.Equal(0, _log.Investments);
    }

    [Fact]
    public async Task UpdatePortfolioAsync_ChangesName()
    {
        await _service.UpdatePortfolioAsync(new UpdatePortfolioRequest(1, "Российские акции"));

        Assert.Equal("Российские акции", _factory.Data.Portfolios.Single(p => p.Id == 1).Name);
        Assert.Equal(1, _log.Investments);
    }

    [Fact]
    public async Task UpdatePortfolioAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdatePortfolioAsync(new UpdatePortfolioRequest(999, "X")));
    }

    [Fact]
    public async Task ArchivePortfolioAsync_ArchivesItsPositions()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);
        AddPosition(2, 1, "Газпром", price: 100m);

        await _service.ArchivePortfolioAsync(1);

        Assert.True(_factory.Data.Portfolios.Single(p => p.Id == 1).IsArchived);
        Assert.All(_factory.Data.Positions, p => Assert.True(p.IsArchived));
        Assert.Equal(1, _log.Investments);
    }

    [Fact]
    public async Task ArchivePortfolioAsync_PositionStillHeld_ThrowsAndChangesNothing()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);
        AddDeal(1, 1, DealType.Buy, 5m, 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ArchivePortfolioAsync(1));

        Assert.False(_factory.Data.Portfolios.Single(p => p.Id == 1).IsArchived);
        Assert.False(_factory.Data.Positions.Single().IsArchived);
    }

    [Fact]
    public async Task DeletePortfolioAsync_WithPositions_ThrowsRule8()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeletePortfolioAsync(1));

        Assert.Contains(_factory.Data.Portfolios, p => p.Id == 1);
    }

    [Fact]
    public async Task DeletePortfolioAsync_Empty_RemovesIt()
    {
        await _service.DeletePortfolioAsync(2);

        Assert.DoesNotContain(_factory.Data.Portfolios, p => p.Id == 2);
        Assert.Equal(1, _log.Investments);
    }

    // ---------- Позиции ----------

    [Fact]
    public async Task CreatePositionAsync_SavesPositionAndSendsMessage()
    {
        var summary = await _service.CreatePositionAsync(
            new CreatePositionRequest(1, " Сбербанк ", InstrumentType.Stock, 250m));

        var saved = Assert.Single(_factory.Data.Positions);
        Assert.Equal("Сбербанк", saved.Name);
        Assert.Equal(250m, saved.CurrentPrice);
        Assert.Equal(summary.Id, saved.Id);
        Assert.Equal(0m, summary.Quantity);
        Assert.Equal(1, _log.Investments);
    }

    [Fact]
    public async Task CreatePositionAsync_ArchivedPortfolio_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreatePositionAsync(new CreatePositionRequest(3, "X", InstrumentType.Stock, 10m)));
    }

    [Fact]
    public async Task CreatePositionAsync_UnknownPortfolio_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreatePositionAsync(new CreatePositionRequest(999, "X", InstrumentType.Stock, 10m)));
    }

    [Fact]
    public async Task CreatePositionAsync_InvalidPrice_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreatePositionAsync(new CreatePositionRequest(1, "X", InstrumentType.Stock, 0m)));

        Assert.Empty(_factory.Data.Positions);
    }

    [Fact]
    public async Task UpdatePositionAsync_ChangesNameOnly()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);

        await _service.UpdatePositionAsync(new UpdatePositionRequest(1, "Сбер"));

        var position = _factory.Data.Positions.Single();
        Assert.Equal("Сбер", position.Name);
        Assert.Equal(100m, position.CurrentPrice);
        Assert.Equal(InstrumentType.Stock, position.InstrumentType);
    }

    [Fact]
    public async Task SetCurrentPriceAsync_UpdatesPriceAndSendsMessage()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);

        await _service.SetCurrentPriceAsync(1, 180m);

        Assert.Equal(180m, _factory.Data.Positions.Single().CurrentPrice);
        Assert.Equal(1, _log.Investments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task SetCurrentPriceAsync_NonPositive_Throws(int price)
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SetCurrentPriceAsync(1, price));

        Assert.Equal(100m, _factory.Data.Positions.Single().CurrentPrice);
    }

    [Fact]
    public async Task SetCurrentPriceAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SetCurrentPriceAsync(999, 10m));
    }

    [Fact]
    public async Task ArchivePositionAsync_WithQuantity_Throws()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);
        AddDeal(1, 1, DealType.Buy, 5m, 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ArchivePositionAsync(1));

        Assert.False(_factory.Data.Positions.Single().IsArchived);
    }

    [Fact]
    public async Task ArchivePositionAsync_SoldOut_Archives()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);
        AddDeal(1, 1, DealType.Buy, 5m, 100m);
        AddDeal(2, 1, DealType.Sell, 5m, 120m);

        await _service.ArchivePositionAsync(1);

        Assert.True(_factory.Data.Positions.Single().IsArchived);
    }

    [Fact]
    public async Task DeletePositionAsync_WithDeals_ThrowsRule8()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);
        AddDeal(1, 1, DealType.Buy, 5m, 100m);
        AddDeal(2, 1, DealType.Sell, 5m, 120m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeletePositionAsync(1));

        Assert.Single(_factory.Data.Positions);
    }

    [Fact]
    public async Task DeletePositionAsync_WithoutDeals_RemovesIt()
    {
        AddPosition(1, 1, "Сбербанк", price: 100m);

        await _service.DeletePositionAsync(1);

        Assert.Empty(_factory.Data.Positions);
        Assert.Equal(1, _log.Investments);
    }
}