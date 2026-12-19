using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

public class DemoDataSeederTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly AccountService _accounts;
    private readonly DemoDataSeeder _seeder;

    public DemoDataSeederTests()
    {
        var messenger = new StrongReferenceMessenger();
        _accounts = new AccountService(_factory, messenger);
        _seeder = new DemoDataSeeder(
            _accounts,
            new CategoryService(_factory, messenger),
            new TransactionService(_factory, messenger),
            new PortfolioService(_factory, messenger),
            new DealService(_factory, messenger));
    }

    [Fact]
    public async Task SeedAsync_EmptyDatabase_CreatesAccountsCategoriesAndTransactions()
    {
        var created = await _seeder.SeedAsync(Today);

        Assert.Equal(4, _factory.Data.Accounts.Count);
        Assert.NotEmpty(_factory.Data.Categories);
        Assert.Equal(created, _factory.Data.Transactions.Count);
        Assert.InRange(created, 90, 150);
    }

    [Fact]
    public async Task SeedAsync_CreatesOperationsInEachOfLastSixMonths()
    {
        await _seeder.SeedAsync(Today);

        var months = _factory.Data.Transactions
            .Select(t => (t.Date.Year, t.Date.Month))
            .Distinct()
            .Count();
        Assert.Equal(6, months);
    }

    [Fact]
    public async Task SeedAsync_DoesNotCreateOperationsInTheFuture()
    {
        await _seeder.SeedAsync(Today);

        Assert.All(_factory.Data.Transactions, t => Assert.True(t.Date <= Today));
        Assert.All(_factory.Data.Transactions, t => Assert.True(t.Date >= new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public async Task SeedAsync_KeepsAccountBalancesNonNegative()
    {
        await _seeder.SeedAsync(Today);

        var balances = await _accounts.GetBalancesAsync(includeArchived: true);
        Assert.All(balances, b => Assert.True(b.Balance >= 0m, $"{b.Name}: {b.Balance}"));
    }

    [Fact]
    public async Task SeedAsync_DatabaseWithAccounts_DoesNothing()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Моя карта", Type = AccountType.Debit });

        var created = await _seeder.SeedAsync(Today);

        Assert.Equal(0, created);
        Assert.Single(_factory.Data.Accounts);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_DoesNotDuplicateData()
    {
        await _seeder.SeedAsync(Today);
        var transactionsAfterFirst = _factory.Data.Transactions.Count;

        var second = await _seeder.SeedAsync(Today);

        Assert.Equal(0, second);
        Assert.Equal(transactionsAfterFirst, _factory.Data.Transactions.Count);
    }

    [Fact]
    public async Task SeedAsync_CreatesPortfoliosPositionsAndDeals()
    {
        await _seeder.SeedAsync(Today);

        Assert.Equal(2, _factory.Data.Portfolios.Count);
        Assert.Equal(4, _factory.Data.Positions.Count);
        Assert.Equal(6, _factory.Data.Deals.Count);
        Assert.All(_factory.Data.Deals, d => Assert.True(d.Date <= Today));
    }

    [Fact]
    public async Task SeedAsync_PortfoliosHaveProfitableHoldings()
    {
        await _seeder.SeedAsync(Today);

        var summaries = await new PortfolioService(_factory, new StrongReferenceMessenger())
            .GetSummariesAsync(includeArchived: false);

        Assert.All(summaries, s => Assert.True(s.Invested > 0m));
        Assert.Contains(summaries, s => s.Profit > 0m);
    }
}