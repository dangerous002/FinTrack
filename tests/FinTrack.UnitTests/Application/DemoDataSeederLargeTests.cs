using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

public class DemoDataSeederLargeTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();

    private DemoDataSeeder CreateSeeder(FakeUnitOfWorkFactory? factory = null)
    {
        var f = factory ?? _factory;
        var messenger = new StrongReferenceMessenger();
        return new DemoDataSeeder(
            new AccountService(f, messenger),
            new CategoryService(f, messenger),
            new TransactionService(f, messenger),
            new PortfolioService(f, messenger),
            new DealService(f, messenger));
    }

    [Fact]
    public async Task SeedLarge_CreatesTenThousandOperations()
    {
        var created = await CreateSeeder().SeedLargeAsync(Today);

        Assert.Equal(DemoDataSeeder.LargeOperationsCount, created);
        Assert.Equal(created, _factory.Data.Transactions.Count);
    }

    [Fact]
    public async Task SeedLarge_SpansThirtySixMonthsAndNothingInTheFuture()
    {
        await CreateSeeder().SeedLargeAsync(Today);

        var dates = _factory.Data.Transactions.Select(t => t.Date).ToList();
        Assert.True(dates.Max() <= Today);
        Assert.True(dates.Min() >= new DateOnly(2023, 12, 1));
        var months = dates.Select(d => (d.Year, d.Month)).Distinct().Count();
        Assert.Equal(36, months);
    }

    [Fact]
    public async Task SeedLarge_KeepsAccountBalancesNonNegative()
    {
        var seeder = CreateSeeder();
        await seeder.SeedLargeAsync(Today);

        var balances = await new AccountService(_factory, new StrongReferenceMessenger())
            .GetBalancesAsync(includeArchived: true);
        Assert.All(balances, b => Assert.True(b.Balance >= 0m, $"{b.Name}: {b.Balance}"));
    }

    [Fact]
    public async Task SeedLarge_IsRepeatable()
    {
        await CreateSeeder().SeedLargeAsync(Today);
        var second = new FakeUnitOfWorkFactory();
        await CreateSeeder(second).SeedLargeAsync(Today);

        static List<(DateOnly, decimal, int, int?)> Snapshot(FakeUnitOfWorkFactory f)
            => f.Data.Transactions.Select(t => (t.Date, t.Amount, t.AccountId, t.CategoryId)).ToList();

        Assert.Equal(Snapshot(_factory), Snapshot(second));
    }

    [Fact]
    public async Task SeedLarge_CreatesInvestmentsToo()
    {
        await CreateSeeder().SeedLargeAsync(Today);

        Assert.Equal(2, _factory.Data.Portfolios.Count);
        Assert.Equal(6, _factory.Data.Deals.Count);
    }

    [Fact]
    public async Task SeedLarge_DatabaseWithAccounts_DoesNothing()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Моя карта", Type = AccountType.Debit });

        var created = await CreateSeeder().SeedLargeAsync(Today);

        Assert.Equal(0, created);
        Assert.Empty(_factory.Data.Transactions);
    }
}