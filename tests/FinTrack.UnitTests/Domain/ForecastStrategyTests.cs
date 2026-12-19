using FinTrack.Domain.Forecasting;

namespace FinTrack.UnitTests.Domain;

public class ForecastStrategyTests
{
    private readonly AverageForecastStrategy _average = new();
    private readonly TrendForecastStrategy _trend = new();

    // ---------- Среднее (правило 11) ----------

    [Fact]
    public void Average_ThreeMonths_ReturnsMeanRoundedToKopeck()
    {
        Assert.Equal(233.33m, _average.Forecast([100m, 200m, 400m]));
    }

    [Fact]
    public void Average_MoreThanThreeMonths_UsesLastThreeOnly()
    {
        Assert.Equal(200m, _average.Forecast([1000m, 100m, 200m, 300m]));
    }

    [Theory]
    [InlineData(500, 500)]
    [InlineData(300, 200)]   // [100, 300] → 200
    public void Average_FewerThanThreeMonths_UsesAvailable(int last, int expected)
    {
        IReadOnlyList<decimal> history = last == 500 ? [500m] : [100m, 300m];

        Assert.Equal(expected, _average.Forecast(history));
    }

    [Fact]
    public void Average_EmptyHistory_ReturnsZero()
    {
        Assert.Equal(0m, _average.Forecast([]));
    }

    // ---------- Линейный тренд ----------

    [Fact]
    public void Trend_GrowingByHundredEachMonth_ContinuesTheLine()
    {
        Assert.Equal(400m, _trend.Forecast([100m, 200m, 300m]));
    }

    [Fact]
    public void Trend_FlatHistory_ReturnsSameValue()
    {
        Assert.Equal(100m, _trend.Forecast([100m, 100m, 100m]));
    }

    [Fact]
    public void Trend_FallingBelowZero_IsClampedToZero()
    {
        Assert.Equal(0m, _trend.Forecast([300m, 200m, 100m]));
    }

    [Fact]
    public void Trend_SingleMonth_ReturnsThatMonth()
    {
        Assert.Equal(750m, _trend.Forecast([750m]));
    }

    [Fact]
    public void Trend_MoreThanSixMonths_UsesLastSixOnly()
    {
        Assert.Equal(700m, _trend.Forecast([1000m, 1000m, 100m, 200m, 300m, 400m, 500m, 600m]));
    }

    [Fact]
    public void Trend_EmptyHistory_ReturnsZero()
    {
        Assert.Equal(0m, _trend.Forecast([]));
    }
}