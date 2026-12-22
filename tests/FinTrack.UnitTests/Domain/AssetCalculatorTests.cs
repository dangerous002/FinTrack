using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

// Поправьте namespace под папку, где лежат остальные тесты калькуляторов.
namespace FinTrack.UnitTests.Domain;

public class AssetCalculatorTests
{
    private static readonly DateOnly SaleDate = new(2026, 11, 10);

    private static Asset Make(
        AssetStatus status = AssetStatus.InStock,
        decimal purchase = 100_000m,
        decimal extra = 5_000m,
        decimal? salePrice = null,
        DateOnly? saleDate = null)
        => new()
        {
            Name = "Ноутбук",
            Group = AssetGroup.Electronics,
            PurchasePrice = purchase,
            ExtraCosts = extra,
            Status = status,
            SalePrice = salePrice,
            SaleDate = saleDate
        };

    // ---------- Стоимость ----------

    [Fact]
    public void Cost_IsPurchasePricePlusExtraCosts()
    {
        Assert.Equal(105_000m, AssetCalculator.Cost(Make()));
    }

    [Theory]
    [InlineData(AssetStatus.InStock)]
    [InlineData(AssetStatus.ForSale)]
    public void CurrentValue_NotSold_IsCost(AssetStatus status)
    {
        Assert.Equal(105_000m, AssetCalculator.CurrentValue(Make(status)));
    }

    [Fact]
    public void CurrentValue_Sold_IsZero()
    {
        var asset = Make(AssetStatus.Sold, salePrice: 120_000m, saleDate: SaleDate);

        Assert.Equal(0m, AssetCalculator.CurrentValue(asset));
    }

    // ---------- Стоимость на дату ----------

    [Theory]
    [InlineData(AssetStatus.InStock)]
    [InlineData(AssetStatus.ForSale)]
    public void ValueAt_NotSold_IsCostOnAnyDate(AssetStatus status)
    {
        Assert.Equal(105_000m, AssetCalculator.ValueAt(Make(status), new DateOnly(2020, 1, 1)));
    }

    [Fact]
    public void ValueAt_Sold_BeforeSaleDate_IsCost()
    {
        var asset = Make(AssetStatus.Sold, salePrice: 120_000m, saleDate: SaleDate);

        Assert.Equal(105_000m, AssetCalculator.ValueAt(asset, SaleDate.AddDays(-1)));
    }

    [Theory]
    [InlineData(0)]   // в день продажи деньги уже на счёте
    [InlineData(1)]
    [InlineData(90)]
    public void ValueAt_Sold_OnOrAfterSaleDate_IsZero(int daysAfter)
    {
        var asset = Make(AssetStatus.Sold, salePrice: 120_000m, saleDate: SaleDate);

        Assert.Equal(0m, AssetCalculator.ValueAt(asset, SaleDate.AddDays(daysAfter)));
    }

    [Fact]
    public void ValueAt_SoldWithoutSaleDate_IsZero()
    {
        var asset = Make(AssetStatus.Sold, salePrice: 120_000m);

        Assert.Equal(0m, AssetCalculator.ValueAt(asset, new DateOnly(2026, 1, 1)));
    }

    // ---------- Прибыль ----------

    [Fact]
    public void Profit_SoldAboveCost_IsPositive()
    {
        var asset = Make(AssetStatus.Sold, salePrice: 120_000m, saleDate: SaleDate);

        Assert.Equal(15_000m, AssetCalculator.Profit(asset));
    }

    [Fact]
    public void Profit_SoldBelowCost_IsNegative()
    {
        var asset = Make(AssetStatus.Sold, salePrice: 90_000m, saleDate: SaleDate);

        Assert.Equal(-15_000m, AssetCalculator.Profit(asset));
    }

    [Theory]
    [InlineData(AssetStatus.InStock)]
    [InlineData(AssetStatus.ForSale)]
    public void Profit_NotSold_IsNull(AssetStatus status)
    {
        Assert.Null(AssetCalculator.Profit(Make(status)));
    }

    [Fact]
    public void Profit_SoldWithoutPrice_IsNull()
    {
        Assert.Null(AssetCalculator.Profit(Make(AssetStatus.Sold)));
    }

    // ---------- Процент прибыли ----------

    [Theory]
    [InlineData(100_000, 0, 120_000, 20.0)]
    [InlineData(100_000, 0, 90_000, -10.0)]
    [InlineData(80_000, 0, 100_000, 25.0)]
    [InlineData(2, 1, 4, 33.3)]   // 1 / 3 = 33,33…
    public void ProfitPercent_IsProfitDividedByCost(decimal purchase, decimal extra, decimal salePrice, double expected)
    {
        var asset = Make(AssetStatus.Sold, purchase, extra, salePrice, SaleDate);

        Assert.Equal((decimal)expected, AssetCalculator.ProfitPercent(asset));
    }

    [Fact]
    public void ProfitPercent_ZeroCost_IsNull()
    {
        var asset = Make(AssetStatus.Sold, purchase: 0m, extra: 0m, salePrice: 500m, saleDate: SaleDate);

        Assert.Null(AssetCalculator.ProfitPercent(asset));
    }

    [Fact]
    public void ProfitPercent_NotSold_IsNull()
    {
        Assert.Null(AssetCalculator.ProfitPercent(Make()));
    }
}