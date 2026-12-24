using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

public class DemoDataSeederAssetTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    private DemoDataSeeder Create(bool withAssets)
        => new(
            new AccountService(_factory, _messenger),
            new CategoryService(_factory, _messenger),
            new TransactionService(_factory, _messenger),
            new PortfolioService(_factory, _messenger),
            new DealService(_factory, _messenger),
            withAssets ? new AssetService(_factory, _messenger) : null);

    [Fact]
    public async Task Seed_WithAssetService_CreatesAssetsInAllStatuses()
    {
        await Create(withAssets: true).SeedAsync(Today);

        var assets = _factory.Data.Assets;
        Assert.Equal(5, assets.Count);
        Assert.Equal(1, assets.Count(a => a.Status == AssetStatus.ForSale));
        Assert.Equal(2, assets.Count(a => a.Status == AssetStatus.InStock));
        Assert.Equal(2, assets.Count(a => a.Status == AssetStatus.Sold));
    }

    [Fact]
    public async Task Seed_SoldAssets_HaveIncomeOnTheCardWithSaleCategory()
    {
        await Create(withAssets: true).SeedAsync(Today);

        var card = _factory.Data.Accounts.Single(a => a.Name == "Карта");
        var category = _factory.Data.Categories.Single(c => c.Name == AssetService.SaleCategoryName);
        var saleIncomes = _factory.Data.Transactions
            .Where(t => t.Note is not null && t.Note.StartsWith("Продажа:"))
            .ToList();

        Assert.Equal(2, saleIncomes.Count);
        Assert.All(saleIncomes, t =>
        {
            Assert.Equal(TransactionType.Income, t.Type);
            Assert.Equal(card.Id, t.AccountId);
        });
        Assert.All(_factory.Data.Assets.Where(a => a.Status == AssetStatus.Sold),
            a => Assert.Equal(card.Id, a.SaleAccountId));
        Assert.NotNull(category);
    }

    [Fact]
    public async Task Seed_WithoutAssetService_CreatesNoAssets()
    {
        await Create(withAssets: false).SeedAsync(Today);

        Assert.Empty(_factory.Data.Assets);
    }
}