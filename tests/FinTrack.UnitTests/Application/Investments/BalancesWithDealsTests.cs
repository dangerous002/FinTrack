using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

public class BalancesWithDealsTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();

    public BalancesWithDealsTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Брокерский", Type = AccountType.Debit, InitialBalance = 10_000m });
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Основной" });
        _factory.Data.Positions.Add(new Position { Id = 1, PortfolioId = 1, Name = "Сбербанк", InstrumentType = InstrumentType.Stock });
        _factory.Data.Deals.AddRange(
        [
            new Deal { Id = 1, PositionId = 1, AccountId = 1, Date = Today.AddDays(-5), Type = DealType.Buy, Quantity = 10m, Price = 100m },
            new Deal { Id = 2, PositionId = 1, AccountId = 1, Date = Today.AddDays(-2), Type = DealType.Sell, Quantity = 4m, Price = 150m }
        ]);
    }

    [Fact]
    public async Task GetBalancesAsync_IncludesDeals()
    {
        var service = new AccountService(_factory, new StrongReferenceMessenger());

        var balances = await service.GetBalancesAsync(includeArchived: false);

        // 10 000 − 1000 (покупка) + 600 (продажа)
        Assert.Equal(9_600m, Assert.Single(balances).Balance);
    }

    [Fact]
    public async Task GetNetWorthAsync_IncludesDeals()
    {
        var service = new NetWorthService(_factory);
        var period = Period.Containing(PeriodKind.Month, Today);

        var result = await service.GetNetWorthAsync(period, Today);

        Assert.Equal(9_600m, result.Value);
    }
}