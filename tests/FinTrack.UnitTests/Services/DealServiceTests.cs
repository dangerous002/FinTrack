using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

public class DealServiceTests
{
    private sealed class MessageLog
    {
        public int Investments { get; set; }
        public int Accounts { get; set; }
    }

    private const int DebitAccountId = 1;
    private const int DepositAccountId = 2;
    private const int ArchivedAccountId = 3;
    private const int StockPositionId = 1;
    private const int CryptoPositionId = 2;
    private const int ArchivedPositionId = 3;

    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly MessageLog _log = new();
    private readonly DealService _service;

    public DealServiceTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = DebitAccountId, Name = "Брокерский", Type = AccountType.Debit, InitialBalance = 10_000m },
            new Account { Id = DepositAccountId, Name = "Вклад", Type = AccountType.Deposit, InitialBalance = 5_000m },
            new Account { Id = ArchivedAccountId, Name = "Старый", Type = AccountType.Debit, IsArchived = true }
        ]);
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Основной" });
        _factory.Data.Positions.AddRange(
        [
            new Position { Id = StockPositionId, PortfolioId = 1, Name = "Сбербанк", InstrumentType = InstrumentType.Stock },
            new Position { Id = CryptoPositionId, PortfolioId = 1, Name = "Bitcoin", InstrumentType = InstrumentType.Crypto },
            new Position { Id = ArchivedPositionId, PortfolioId = 1, Name = "Архивная", InstrumentType = InstrumentType.Stock, IsArchived = true }
        ]);

        _messenger.Register<MessageLog, InvestmentsChanged>(_log, static (r, _) => r.Investments++);
        _messenger.Register<MessageLog, AccountsChanged>(_log, static (r, _) => r.Accounts++);

        _service = new DealService(_factory, _messenger);
    }

    private static CreateDealRequest Request(
        DealType type,
        decimal quantity,
        decimal price,
        int positionId = StockPositionId,
        int accountId = DebitAccountId)
        => new(positionId, accountId, Today, type, quantity, price);

    private void SeedBuy(int positionId, decimal quantity, decimal price, int id = 100)
        => _factory.Data.Deals.Add(new Deal
        {
            Id = id,
            PositionId = positionId,
            AccountId = DebitAccountId,
            Date = Today.AddDays(-10),
            Type = DealType.Buy,
            Quantity = quantity,
            Price = price
        });

    [Fact]
    public async Task CreateAsync_Buy_SavesDealAndReturnsDto()
    {
        var dto = await _service.CreateAsync(Request(DealType.Buy, 5m, 100m));

        var saved = Assert.Single(_factory.Data.Deals);
        Assert.Equal(dto.Id, saved.Id);
        Assert.Equal(StockPositionId, saved.PositionId);
        Assert.Equal(DebitAccountId, saved.AccountId);
        Assert.Equal("Брокерский", dto.AccountName);
        Assert.Equal(500m, dto.Amount);
    }

    [Fact]
    public async Task CreateAsync_Buy_DecreasesAccountBalance()
    {
        await _service.CreateAsync(Request(DealType.Buy, 5m, 100m));

        var account = _factory.Data.Accounts.Single(a => a.Id == DebitAccountId);
        var balance = BalanceCalculator.Calculate(account, _factory.Data.Transactions, _factory.Data.Deals);
        Assert.Equal(9_500m, balance);
    }

    [Fact]
    public async Task CreateAsync_SellWithinQuantity_IncreasesAccountBalance()
    {
        SeedBuy(StockPositionId, 10m, 100m);

        await _service.CreateAsync(Request(DealType.Sell, 4m, 150m));

        var account = _factory.Data.Accounts.Single(a => a.Id == DebitAccountId);
        var balance = BalanceCalculator.Calculate(account, _factory.Data.Transactions, _factory.Data.Deals);
        // 10 000 − 1000 (покупка) + 600 (продажа)
        Assert.Equal(9_600m, balance);
    }

    [Fact]
    public async Task CreateAsync_SellExactlyWhatIsHeld_Succeeds()
    {
        SeedBuy(StockPositionId, 10m, 100m);

        await _service.CreateAsync(Request(DealType.Sell, 10m, 150m));

        Assert.Equal(2, _factory.Data.Deals.Count);
    }

    [Fact]
    public async Task CreateAsync_SellMoreThanHeld_ThrowsAndSavesNothing()
    {
        SeedBuy(StockPositionId, 10m, 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Sell, 11m, 150m)));

        Assert.Single(_factory.Data.Deals);
    }

    [Fact]
    public async Task CreateAsync_SellFromEmptyPosition_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Sell, 1m, 150m)));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-1, 100)]
    [InlineData(5, 0)]
    [InlineData(5, -10)]
    public async Task CreateAsync_NonPositiveQuantityOrPrice_Throws(int quantity, int price)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Buy, quantity, price)));

        Assert.Empty(_factory.Data.Deals);
    }

    [Fact]
    public async Task CreateAsync_FractionalQuantityForStock_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Buy, 1.5m, 100m)));
    }

    [Fact]
    public async Task CreateAsync_FractionalQuantityForCrypto_Succeeds()
    {
        await _service.CreateAsync(Request(DealType.Buy, 0.5m, 4_000_000m, CryptoPositionId));

        Assert.Single(_factory.Data.Deals);
    }

    [Fact]
    public async Task CreateAsync_DepositAccount_IsAllowed()
    {
        // Правило 3: вклады и накопительные счета изменяются переводами и сделками.
        await _service.CreateAsync(Request(DealType.Buy, 1m, 100m, accountId: DepositAccountId));

        Assert.Single(_factory.Data.Deals);
    }

    [Fact]
    public async Task CreateAsync_ArchivedAccount_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Buy, 1m, 100m, accountId: ArchivedAccountId)));
    }

    [Fact]
    public async Task CreateAsync_ArchivedPosition_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Buy, 1m, 100m, ArchivedPositionId)));
    }

    [Fact]
    public async Task CreateAsync_UnknownPosition_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreateAsync(Request(DealType.Buy, 1m, 100m, positionId: 999)));
    }

    [Fact]
    public async Task CreateAsync_UnknownAccount_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreateAsync(Request(DealType.Buy, 1m, 100m, accountId: 999)));
    }

    [Fact]
    public async Task CreateAsync_SaveFails_NothingIsSavedAndNoMessagesAreSent()
    {
        // Правило 7: сделка сохраняется целиком или не сохраняется вовсе.
        _factory.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(Request(DealType.Buy, 5m, 100m)));

        Assert.Empty(_factory.Data.Deals);
        Assert.Equal(0, _log.Investments);
        Assert.Equal(0, _log.Accounts);
    }

    [Fact]
    public async Task CreateAsync_Success_SendsInvestmentsAndAccountsChanged()
    {
        await _service.CreateAsync(Request(DealType.Buy, 5m, 100m));

        Assert.Equal(1, _log.Investments);
        Assert.Equal(1, _log.Accounts);
    }

    [Fact]
    public async Task CreateAsync_RuleViolation_SendsNoMessages()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(Request(DealType.Sell, 1m, 100m)));

        Assert.Equal(0, _log.Investments);
        Assert.Equal(0, _log.Accounts);
    }

    [Fact]
    public async Task ListByPositionAsync_ReturnsNewestFirstWithAccountNames()
    {
        _factory.Data.Deals.AddRange(
        [
            new Deal { Id = 1, PositionId = StockPositionId, AccountId = DebitAccountId, Date = Today.AddDays(-5), Type = DealType.Buy, Quantity = 1m, Price = 100m },
            new Deal { Id = 2, PositionId = StockPositionId, AccountId = DepositAccountId, Date = Today.AddDays(-1), Type = DealType.Buy, Quantity = 2m, Price = 110m },
            new Deal { Id = 3, PositionId = CryptoPositionId, AccountId = DebitAccountId, Date = Today, Type = DealType.Buy, Quantity = 1m, Price = 1m }
        ]);

        var deals = await _service.ListByPositionAsync(StockPositionId);

        Assert.Equal([2, 1], deals.Select(d => d.Id).ToArray());
        Assert.Equal("Вклад", deals[0].AccountName);
        Assert.Equal("Брокерский", deals[1].AccountName);
    }
}