using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правило 12: имущество входит в капитал, пока не продано; после продажи его заменяют деньги на счёте.
public class NetWorthServiceAssetTests
{
    private static readonly Period November = Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 1));
    private static readonly DateOnly Later = new(2026, 12, 15);
    private static readonly DateOnly SaleDate = new(2026, 11, 18);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly NetWorthService _service;

    public NetWorthServiceAssetTests()
    {
        _service = new NetWorthService(_factory);
        _factory.Data.Accounts.Add(new Account
        {
            Id = 1,
            Name = "Карта",
            Type = AccountType.Debit,
            InitialBalance = 500m
        });
    }

    private void AddAsset(AssetStatus status = AssetStatus.InStock, DateOnly? saleDate = null, decimal? salePrice = null)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = _factory.Data.Assets.Count + 1,
            Name = "Ноутбук",
            Group = AssetGroup.Electronics,
            PurchasePrice = 100_000m,
            ExtraCosts = 5_000m,
            Status = status,
            SaleDate = saleDate,
            SalePrice = salePrice,
            SaleAccountId = saleDate is null ? null : 1
        });

    // Как в AssetService.SellAsync: доход на счёт в день продажи.
    private void AddSaleIncome(decimal amount)
        => _factory.Data.Transactions.Add(new Transaction
        {
            Id = _factory.Data.Transactions.Count + 1,
            Date = SaleDate,
            Type = TransactionType.Income,
            Amount = amount,
            AccountId = 1,
            CategoryId = 10
        });

    [Theory]
    [InlineData(AssetStatus.InStock)]
    [InlineData(AssetStatus.ForSale)]
    public async Task GetNetWorth_AddsCostOfUnsoldAssets(AssetStatus status)
    {
        AddAsset(status);

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(105_500m, result.Value);
        Assert.Equal(500m, result.AccountsValue);
        Assert.Equal(105_000m, result.AssetsValue);
    }

    [Fact]
    public async Task GetNetWorth_SoldAsset_IsReplacedByMoneyOnAccount()
    {
        AddAsset(AssetStatus.Sold, SaleDate, 120_000m);
        AddSaleIncome(120_000m);

        var result = await _service.GetNetWorthAsync(November, Later);

        Assert.Equal(120_500m, result.Value);   // 500 + 120 000, имущества уже нет
        Assert.Equal(0m, result.AssetsValue);
    }

    [Fact]
    public async Task GetNetWorth_SaleInPeriod_ChangeEqualsProfit()
    {
        AddAsset(AssetStatus.Sold, SaleDate, 120_000m);
        AddSaleIncome(120_000m);

        var result = await _service.GetNetWorthAsync(November, Later);

        // К концу октября: 500 + вещь 105 000 = 105 500; к концу ноября: 120 500.
        Assert.Equal(15_000m, result.Change);
    }

    [Fact]
    public async Task GetNetWorth_SaleDateAfterToday_AssetStillCountedAndIncomeNotYet()
    {
        AddAsset(AssetStatus.Sold, SaleDate, 120_000m);
        AddSaleIncome(120_000m);

        var result = await _service.GetNetWorthAsync(November, today: new DateOnly(2026, 11, 10));

        Assert.Equal(105_500m, result.Value);
        Assert.Equal(105_000m, result.AssetsValue);
    }

    [Fact]
    public async Task GetHistory_AssetCountedUntilSaleMonth()
    {
        AddAsset(AssetStatus.Sold, SaleDate, 120_000m);
        AddSaleIncome(120_000m);

        var history = await _service.GetHistoryAsync(November, Later);

        // Июнь – октябрь: счёт 500 + вещь 105 000; ноябрь: счёт 120 500.
        Assert.Equal(
            [105_500m, 105_500m, 105_500m, 105_500m, 105_500m, 120_500m],
            history.Select(p => p.Value));
    }
}