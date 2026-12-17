using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.UnitTests.Domain;

public class PositionCalculatorTests
{
    private static Deal Buy(int id, int day, decimal quantity, decimal price) => new()
    {
        Id = id,
        Date = new DateOnly(2026, 11, day),
        Type = DealType.Buy,
        Quantity = quantity,
        Price = price
    };

    private static Deal Sell(int id, int day, decimal quantity, decimal price) => new()
    {
        Id = id,
        Date = new DateOnly(2026, 11, day),
        Type = DealType.Sell,
        Quantity = quantity,
        Price = price
    };

    [Fact]
    public void Calculate_NoDeals_ReturnsZeros()
    {
        var stats = PositionCalculator.Calculate(100m, []);

        Assert.Equal(0m, stats.Quantity);
        Assert.Equal(0m, stats.AveragePrice);
        Assert.Equal(0m, stats.Invested);
        Assert.Equal(0m, stats.Value);
        Assert.Equal(0m, stats.Profit);
        Assert.Null(stats.ProfitPercent);
    }

    [Fact]
    public void Calculate_SingleBuy_ValueAndProfitFromCurrentPrice()
    {
        var stats = PositionCalculator.Calculate(120m, [Buy(1, 1, 10m, 100m)]);

        Assert.Equal(10m, stats.Quantity);
        Assert.Equal(100m, stats.AveragePrice);
        Assert.Equal(1000m, stats.Invested);
        Assert.Equal(1200m, stats.Value);
        Assert.Equal(200m, stats.Profit);
        Assert.Equal(20m, stats.ProfitPercent);
    }

    [Fact]
    public void Calculate_TwoBuys_UsesWeightedAveragePrice()
    {
        var stats = PositionCalculator.Calculate(
            175m,
            [Buy(1, 1, 10m, 100m), Buy(2, 2, 30m, 200m)]);

        Assert.Equal(40m, stats.Quantity);
        Assert.Equal(7000m, stats.Invested);
        Assert.Equal(175m, stats.AveragePrice);
        Assert.Equal(0m, stats.Profit);
    }

    [Fact]
    public void Calculate_Sell_ReducesQuantityAndKeepsAveragePrice()
    {
        var stats = PositionCalculator.Calculate(
            130m,
            [Buy(1, 1, 10m, 100m), Sell(2, 2, 4m, 150m)]);

        Assert.Equal(6m, stats.Quantity);
        Assert.Equal(100m, stats.AveragePrice);
        Assert.Equal(600m, stats.Invested);
        Assert.Equal(780m, stats.Value);
        Assert.Equal(180m, stats.Profit);
        Assert.Equal(30m, stats.ProfitPercent);
    }

    [Fact]
    public void Calculate_SellEverything_ReturnsEmptyPosition()
    {
        var stats = PositionCalculator.Calculate(
            150m,
            [Buy(1, 1, 10m, 100m), Sell(2, 2, 10m, 150m)]);

        Assert.Equal(0m, stats.Quantity);
        Assert.Equal(0m, stats.AveragePrice);
        Assert.Equal(0m, stats.Invested);
        Assert.Equal(0m, stats.Value);
        Assert.Null(stats.ProfitPercent);
    }

    [Fact]
    public void Calculate_BuyAfterSell_AveragesWithRemainingQuantity()
    {
        var stats = PositionCalculator.Calculate(
            150m,
            [Buy(1, 1, 10m, 100m), Sell(2, 2, 5m, 150m), Buy(3, 3, 5m, 200m)]);

        Assert.Equal(10m, stats.Quantity);
        Assert.Equal(1500m, stats.Invested);
        Assert.Equal(150m, stats.AveragePrice);
    }

    [Fact]
    public void Calculate_DealsInAnyOrder_AreProcessedByDate()
    {
        // Те же сделки, что в предыдущем тесте, но список перемешан.
        var stats = PositionCalculator.Calculate(
            150m,
            [Buy(3, 3, 5m, 200m), Buy(1, 1, 10m, 100m), Sell(2, 2, 5m, 150m)]);

        Assert.Equal(10m, stats.Quantity);
        Assert.Equal(1500m, stats.Invested);
        Assert.Equal(150m, stats.AveragePrice);
    }

    [Fact]
    public void Calculate_PriceBelowAverage_ReturnsLoss()
    {
        var stats = PositionCalculator.Calculate(80m, [Buy(1, 1, 10m, 100m)]);

        Assert.Equal(-200m, stats.Profit);
        Assert.Equal(-20m, stats.ProfitPercent);
    }

    [Fact]
    public void Calculate_SellMoreThanHeld_DoesNotGoBelowZero()
    {
        // Правило 6 проверяет сервис; расчёт на всякий случай не даёт отрицательного количества.
        var stats = PositionCalculator.Calculate(
            100m,
            [Buy(1, 1, 5m, 100m), Sell(2, 2, 8m, 100m)]);

        Assert.Equal(0m, stats.Quantity);
        Assert.Equal(0m, stats.Invested);
    }

    [Fact]
    public void GetQuantity_ReturnsBuysMinusSells()
    {
        var quantity = PositionCalculator.GetQuantity(
            [Buy(1, 1, 10m, 100m), Sell(2, 2, 3m, 150m), Buy(3, 3, 2.5m, 120m)]);

        Assert.Equal(9.5m, quantity);
    }

    [Fact]
    public void GetQuantity_NoDeals_ReturnsZero()
    {
        Assert.Equal(0m, PositionCalculator.GetQuantity([]));
    }
}