using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

// Имущество: стоимость, статусы и атомарная продажа с доходом на счёт.
public class AssetServiceTests
{
    private sealed class MessageLog
    {
        public int Assets { get; set; }
        public int Transactions { get; set; }
        public int Categories { get; set; }
    }

    private static readonly DateOnly SaleDate = new(2026, 11, 18);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly MessageLog _log = new();
    private readonly AssetService _service;

    public AssetServiceTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Карта", Type = AccountType.Debit, InitialBalance = 0m },
            new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings },
            new Account { Id = 3, Name = "Старый", Type = AccountType.Debit, IsArchived = true }
        ]);

        _messenger.Register<MessageLog, AssetsChanged>(_log, static (r, _) => r.Assets++);
        _messenger.Register<MessageLog, TransactionsChanged>(_log, static (r, _) => r.Transactions++);
        _messenger.Register<MessageLog, CategoriesChanged>(_log, static (r, _) => r.Categories++);

        _service = new AssetService(_factory, _messenger);
    }

    private void AddAsset(
        int id,
        string name = "Ноутбук",
        AssetStatus status = AssetStatus.InStock,
        decimal purchase = 100_000m,
        decimal extra = 5_000m)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = name,
            Group = AssetGroup.Electronics,
            PurchasePrice = purchase,
            ExtraCosts = extra,
            Status = status
        });

    private void AddSoldAsset(int id, string name, decimal salePrice, DateOnly date, int accountId = 1)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = name,
            Group = AssetGroup.Electronics,
            PurchasePrice = 100_000m,
            ExtraCosts = 5_000m,
            Status = AssetStatus.Sold,
            SalePrice = salePrice,
            SaleDate = date,
            SaleAccountId = accountId
        });

    private static CreateAssetRequest NewAsset(
        string name = "Ноутбук",
        decimal purchase = 100_000m,
        decimal extra = 5_000m)
        => new(name, AssetGroup.Electronics, purchase, extra);

    // ---------- Создание ----------

    [Fact]
    public async Task CreateAsync_SavesAssetInStockAndSendsMessage()
    {
        var id = await _service.CreateAsync(NewAsset());

        var saved = Assert.Single(_factory.Data.Assets);
        Assert.Equal(id, saved.Id);
        Assert.Equal("Ноутбук", saved.Name);
        Assert.Equal(AssetGroup.Electronics, saved.Group);
        Assert.Equal(100_000m, saved.PurchasePrice);
        Assert.Equal(5_000m, saved.ExtraCosts);
        Assert.Equal(AssetStatus.InStock, saved.Status);
        Assert.Equal(1, _log.Assets);
    }

    [Fact]
    public async Task CreateAsync_TrimsName_AndAllowsZeroExtraCosts()
    {
        await _service.CreateAsync(NewAsset(name: "  Ноутбук ", extra: 0m));

        var saved = Assert.Single(_factory.Data.Assets);
        Assert.Equal("Ноутбук", saved.Name);
        Assert.Equal(0m, saved.ExtraCosts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyName_Throws(string name)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(NewAsset(name: name)));

        Assert.Empty(_factory.Data.Assets);
        Assert.Equal(0, _log.Assets);
    }

    [Fact]
    public async Task CreateAsync_NameTooLong_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(NewAsset(name: new string('я', 101))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_PurchasePriceNotPositive_Throws(int price)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(NewAsset(purchase: price)));
    }

    [Fact]
    public async Task CreateAsync_NegativeExtraCosts_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(NewAsset(extra: -1m)));
    }

    // ---------- Изменение ----------

    [Fact]
    public async Task UpdateAsync_ChangesFieldsAndKeepsStatus()
    {
        AddAsset(1, status: AssetStatus.ForSale);

        await _service.UpdateAsync(new UpdateAssetRequest(1, " Ноутбук Pro ", AssetGroup.Other, 120_000m, 0m));

        var asset = _factory.Data.Assets.Single();
        Assert.Equal("Ноутбук Pro", asset.Name);
        Assert.Equal(AssetGroup.Other, asset.Group);
        Assert.Equal(120_000m, asset.PurchasePrice);
        Assert.Equal(0m, asset.ExtraCosts);
        Assert.Equal(AssetStatus.ForSale, asset.Status);
        Assert.Equal(1, _log.Assets);
    }

    [Fact]
    public async Task UpdateAsync_Sold_Throws()
    {
        AddSoldAsset(1, "Ноутбук", 120_000m, SaleDate);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.UpdateAsync(new UpdateAssetRequest(1, "Другое", AssetGroup.Other, 1m, 0m)));

        Assert.Equal("Ноутбук", _factory.Data.Assets.Single().Name);
    }

    [Fact]
    public async Task UpdateAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdateAsync(new UpdateAssetRequest(99, "X", AssetGroup.Other, 1m, 0m)));
    }

    // ---------- Статус «В продаже» ----------

    [Fact]
    public async Task SetForSaleAsync_TogglesBetweenInStockAndForSale()
    {
        AddAsset(1);

        await _service.SetForSaleAsync(1, forSale: true);
        Assert.Equal(AssetStatus.ForSale, _factory.Data.Assets.Single().Status);

        await _service.SetForSaleAsync(1, forSale: false);
        Assert.Equal(AssetStatus.InStock, _factory.Data.Assets.Single().Status);
        Assert.Equal(2, _log.Assets);
    }

    [Fact]
    public async Task SetForSaleAsync_Sold_Throws()
    {
        AddSoldAsset(1, "Ноутбук", 120_000m, SaleDate);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SetForSaleAsync(1, forSale: false));

        Assert.Equal(AssetStatus.Sold, _factory.Data.Assets.Single().Status);
    }

    [Fact]
    public async Task SetForSaleAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SetForSaleAsync(99, forSale: true));
    }

    // ---------- Удаление ----------

    [Fact]
    public async Task DeleteAsync_RemovesAssetAndSendsMessage()
    {
        AddAsset(1);

        await _service.DeleteAsync(1);

        Assert.Empty(_factory.Data.Assets);
        Assert.Equal(1, _log.Assets);
    }

    [Fact]
    public async Task DeleteAsync_Sold_Throws()
    {
        AddSoldAsset(1, "Ноутбук", 120_000m, SaleDate);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(1));

        Assert.Single(_factory.Data.Assets);
    }

    [Fact]
    public async Task DeleteAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(99));
    }

    // ---------- Продажа ----------

    [Fact]
    public async Task SellAsync_MarksSoldAndCreatesIncomeWithNewCategory()
    {
        AddAsset(1);

        await _service.SellAsync(new SellAssetRequest(1, 120_000m, SaleDate, AccountId: 1));

        var asset = _factory.Data.Assets.Single();
        Assert.Equal(AssetStatus.Sold, asset.Status);
        Assert.Equal(120_000m, asset.SalePrice);
        Assert.Equal(SaleDate, asset.SaleDate);
        Assert.Equal(1, asset.SaleAccountId);

        var income = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(TransactionType.Income, income.Type);
        Assert.Equal(120_000m, income.Amount);
        Assert.Equal(SaleDate, income.Date);
        Assert.Equal(1, income.AccountId);
        Assert.Null(income.TargetAccountId);
        Assert.Equal("Продажа: Ноутбук", income.Note);

        var category = Assert.Single(_factory.Data.Categories);
        Assert.Equal("Продажа имущества", category.Name);
        Assert.Equal(CategoryKind.Income, category.Kind);
        Assert.Same(category, income.Category);
    }

    [Fact]
    public async Task SellAsync_SendsAllChangeMessages_WhenCategoryCreated()
    {
        AddAsset(1);

        await _service.SellAsync(new SellAssetRequest(1, 120_000m, SaleDate, 1));

        Assert.Equal(1, _log.Assets);
        Assert.Equal(1, _log.Transactions);
        Assert.Equal(1, _log.Categories);
    }

    [Fact]
    public async Task SellAsync_ReusesExistingCategory()
    {
        AddAsset(1);
        _factory.Data.Categories.Add(new Category { Id = 10, Name = "Продажа имущества", Kind = CategoryKind.Income });

        await _service.SellAsync(new SellAssetRequest(1, 120_000m, SaleDate, 1));

        Assert.Single(_factory.Data.Categories);
        Assert.Equal(10, _factory.Data.Transactions.Single().CategoryId);
        Assert.Equal(0, _log.Categories);
        Assert.Equal(1, _log.Transactions);
    }

    [Fact]
    public async Task SellAsync_ArchivedCategory_ThrowsAndChangesNothing()
    {
        AddAsset(1);
        _factory.Data.Categories.Add(new Category
        {
            Id = 10,
            Name = "Продажа имущества",
            Kind = CategoryKind.Income,
            IsArchived = true
        });

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SellAsync(new SellAssetRequest(1, 120_000m, SaleDate, 1)));

        Assert.Empty(_factory.Data.Transactions);
        Assert.Equal(0, _log.Assets);
    }

    [Fact]
    public async Task SellAsync_BelowCost_StillSellsAtGivenPrice()
    {
        AddAsset(1);

        await _service.SellAsync(new SellAssetRequest(1, 50_000m, SaleDate, 1));

        // Убыток допустим: доход всё равно равен реальной цене продажи.
        Assert.Equal(50_000m, _factory.Data.Transactions.Single().Amount);
    }

    [Fact]
    public async Task SellAsync_FailureOnSave_LeavesNoTransactionCategoryOrMessages()
    {
        AddAsset(1);
        _factory.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SellAsync(new SellAssetRequest(1, 120_000m, SaleDate, 1)));

        // Фейк копирует списки, а не сами сущности, поэтому статус вещи тут не проверяем:
        // доход и категория (отдельные записи в списках) не зафиксированы.
        Assert.Empty(_factory.Data.Transactions);
        Assert.Empty(_factory.Data.Categories);
        Assert.Equal(0, _log.Assets);
        Assert.Equal(0, _log.Transactions);
        Assert.Equal(0, _log.Categories);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task SellAsync_PriceNotPositive_Throws(int price)
    {
        AddAsset(1);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SellAsync(new SellAssetRequest(1, price, SaleDate, 1)));

        Assert.Equal(AssetStatus.InStock, _factory.Data.Assets.Single().Status);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task SellAsync_AlreadySold_Throws()
    {
        AddSoldAsset(1, "Ноутбук", 120_000m, SaleDate);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SellAsync(new SellAssetRequest(1, 100_000m, SaleDate, 1)));

        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task SellAsync_UnknownAsset_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.SellAsync(new SellAssetRequest(99, 1m, SaleDate, 1)));
    }

    [Fact]
    public async Task SellAsync_UnknownAccount_ThrowsNotFound()
    {
        AddAsset(1);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.SellAsync(new SellAssetRequest(1, 1m, SaleDate, 99)));
    }

    [Fact]
    public async Task SellAsync_ArchivedAccount_Throws()
    {
        AddAsset(1);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SellAsync(new SellAssetRequest(1, 1m, SaleDate, 3)));
    }

    [Fact]
    public async Task SellAsync_NonDebitAccount_Throws()
    {
        AddAsset(1);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.SellAsync(new SellAssetRequest(1, 1m, SaleDate, 2)));

        Assert.Empty(_factory.Data.Transactions);
    }

    // ---------- Список и сводка ----------

    [Fact]
    public async Task GetAllAsync_ActiveByNameThenSoldByNewestSale()
    {
        AddAsset(1, "Б");
        AddAsset(2, "А", AssetStatus.ForSale);
        AddSoldAsset(3, "Старый", 120_000m, new DateOnly(2026, 11, 1));
        AddSoldAsset(4, "Новый", 120_000m, new DateOnly(2026, 11, 10));

        var result = await _service.GetAllAsync();

        Assert.Equal([2, 1, 4, 3], result.Select(a => a.Id));
    }

    [Fact]
    public async Task GetAllAsync_FillsCostAndSaleDetails()
    {
        AddAsset(1);
        AddSoldAsset(2, "Продан", 120_000m, SaleDate);

        var result = await _service.GetAllAsync();

        var active = result.Single(a => a.Id == 1);
        Assert.Equal(105_000m, active.Cost);
        Assert.Null(active.Profit);
        Assert.Null(active.ProfitPercent);
        Assert.Null(active.SaleAccountName);

        var sold = result.Single(a => a.Id == 2);
        Assert.Equal(15_000m, sold.Profit);
        Assert.Equal(14.3m, sold.ProfitPercent);
        Assert.Equal("Карта", sold.SaleAccountName);
    }

    [Fact]
    public async Task GetSummaryAsync_CountsActiveValueAndSoldProfit()
    {
        AddAsset(1);                                                         // 105 000
        AddAsset(2, "Машина", AssetStatus.ForSale, purchase: 50_000m, extra: 0m); // 50 000
        AddSoldAsset(3, "Продан", 120_000m, SaleDate);                       // прибыль 15 000

        var summary = await _service.GetSummaryAsync();

        Assert.Equal(155_000m, summary.Value);
        Assert.Equal(2, summary.ActiveCount);
        Assert.Equal(15_000m, summary.SoldProfit);
    }

    [Fact]
    public async Task GetSummaryAsync_NoAssets_IsZero()
    {
        var summary = await _service.GetSummaryAsync();

        Assert.Equal(new AssetSummaryDto(0m, 0, 0m), summary);
    }
}