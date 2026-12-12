using FinTrack.Domain.Calculations;

namespace FinTrack.UnitTests.Domain;

public class TrendCalculatorTests
{
    [Fact]
    public void LinearTrend_PointsOnStraightLine_ReturnsSameValues()
    {
        var trend = TrendCalculator.LinearTrend([100m, 200m, 300m]);

        Assert.Equal([100m, 200m, 300m], trend);
    }

    [Fact]
    public void LinearTrend_ScatteredPoints_ReturnsLeastSquaresLine()
    {
        // x̄ = 1, ȳ = 200, наклон 50, сдвиг 150.
        var trend = TrendCalculator.LinearTrend([100m, 300m, 200m]);

        Assert.Equal([150m, 200m, 250m], trend);
    }

    [Fact]
    public void LinearTrend_ConstantSeries_ReturnsSameValues()
    {
        var trend = TrendCalculator.LinearTrend([500m, 500m, 500m, 500m]);

        Assert.Equal([500m, 500m, 500m, 500m], trend);
    }

    [Fact]
    public void LinearTrend_TwoPoints_PassesThroughBoth()
    {
        var trend = TrendCalculator.LinearTrend([100m, 400m]);

        Assert.Equal([100m, 400m], trend);
    }

    [Fact]
    public void LinearTrend_SinglePoint_ReturnsThatPoint()
    {
        Assert.Equal([700m], TrendCalculator.LinearTrend([700m]));
    }

    [Fact]
    public void LinearTrend_EmptySeries_ReturnsEmpty()
    {
        Assert.Empty(TrendCalculator.LinearTrend([]));
    }

    [Fact]
    public void PercentChange_Growth_ReturnsPositivePercent()
    {
        Assert.Equal(50m, TrendCalculator.PercentChange(previous: 100m, current: 150m));
    }

    [Fact]
    public void PercentChange_Decline_ReturnsNegativePercent()
    {
        Assert.Equal(-25m, TrendCalculator.PercentChange(previous: 200m, current: 150m));
    }

    [Fact]
    public void PercentChange_NoChange_ReturnsZero()
    {
        Assert.Equal(0m, TrendCalculator.PercentChange(previous: 300m, current: 300m));
    }

    [Fact]
    public void PercentChange_PreviousIsZero_ReturnsNull()
    {
        Assert.Null(TrendCalculator.PercentChange(previous: 0m, current: 500m));
    }

    [Fact]
    public void PercentChange_NegativePrevious_UsesAbsoluteValue()
    {
        // Было −100, стало −50: дефицит уменьшился, это рост на 50 %.
        Assert.Equal(50m, TrendCalculator.PercentChange(previous: -100m, current: -50m));
    }
}