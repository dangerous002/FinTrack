using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Wpf.Charts;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinTrack.UnitTests.Charts;

[Collection("LiveCharts")]
public class ChartFactoryTests
{
    // ---------- Кольцо расходов ----------

    [Fact]
    public void CreateExpenseDonut_CreatesOneSeriesPerCategoryInGivenOrder()
    {
        var breakdown = new ExpenseBreakdownDto(400m, null,
        [
            new CategoryExpenseDto(10, "Питание", "#2F5FD0", 300m, 75m),
            new CategoryExpenseDto(12, "Транспорт", "#B87400", 100m, 25m)
        ]);

        var series = ChartFactory.CreateExpenseDonut(breakdown);

        Assert.Equal(["Питание", "Транспорт"], series.Select(s => s.Name));
        Assert.Equal([300d, 100d], series.Cast<PieSeries<double>>().Select(s => s.Values!.Single()));
    }

    [Fact]
    public void CreateExpenseDonut_UsesCategoryColor()
    {
        var breakdown = new ExpenseBreakdownDto(100m, null,
        [
            new CategoryExpenseDto(10, "Питание", "#2F5FD0", 100m, 100m)
        ]);

        var series = Assert.Single(ChartFactory.CreateExpenseDonut(breakdown));

        var fill = Assert.IsType<SolidColorPaint>(((PieSeries<double>)series).Fill);
        Assert.Equal(SKColor.Parse("#2F5FD0"), fill.Color);
    }

    [Fact]
    public void CreateExpenseDonut_MakesRingNotPie()
    {
        var breakdown = new ExpenseBreakdownDto(100m, null,
        [
            new CategoryExpenseDto(10, "Питание", "#2F5FD0", 100m, 100m)
        ]);

        var series = (PieSeries<double>)Assert.Single(ChartFactory.CreateExpenseDonut(breakdown));

        Assert.True(series.InnerRadius > 0);
    }

    [Fact]
    public void CreateExpenseDonut_NoCategories_ReturnsNoSeries()
    {
        var series = ChartFactory.CreateExpenseDonut(new ExpenseBreakdownDto(0m, null, []));

        Assert.Empty(series);
    }

    // ---------- Доходы и расходы ----------

    private static readonly IReadOnlyList<MonthlyTotalsDto> Totals =
    [
        new(new DateOnly(2026, 9, 1), 1000m, 400m),
        new(new DateOnly(2026, 10, 1), 1200m, 500m),
        new(new DateOnly(2026, 11, 1), 1400m, 450m)
    ];

    [Fact]
    public void CreateIncomeExpenseBars_CreatesIncomeExpenseAndTrendSeries()
    {
        var model = ChartFactory.CreateIncomeExpenseBars(Totals);

        Assert.Equal(["Доходы", "Расходы", "Тренд доходов"], model.Series.Select(s => s.Name));
        Assert.IsType<ColumnSeries<double>>(model.Series[0]);
        Assert.IsType<ColumnSeries<double>>(model.Series[1]);
        Assert.IsType<LineSeries<double>>(model.Series[2]);
    }

    [Fact]
    public void CreateIncomeExpenseBars_PutsMonthlyValuesIntoSeries()
    {
        var model = ChartFactory.CreateIncomeExpenseBars(Totals);

        Assert.Equal([1000d, 1200d, 1400d], ((ColumnSeries<double>)model.Series[0]).Values!);
        Assert.Equal([400d, 500d, 450d], ((ColumnSeries<double>)model.Series[1]).Values!);
    }

    [Fact]
    public void CreateIncomeExpenseBars_TrendIsLinearTrendOfIncome()
    {
        var model = ChartFactory.CreateIncomeExpenseBars(Totals);

        var expected = TrendCalculator.LinearTrend([1000m, 1200m, 1400m]).Select(v => (double)v);
        Assert.Equal(expected, ((LineSeries<double>)model.Series[2]).Values!);
    }

    [Fact]
    public void CreateIncomeExpenseBars_LabelsMonthsInRussian()
    {
        var model = ChartFactory.CreateIncomeExpenseBars(Totals);

        var axis = Assert.Single(model.XAxes);
        Assert.Equal(["сен", "окт", "ноя"], axis.Labels!);
    }

    [Fact]
    public void CreateIncomeExpenseBars_ValueAxisStartsFromZero()
    {
        var model = ChartFactory.CreateIncomeExpenseBars(Totals);

        var axis = Assert.Single(model.YAxes);
        Assert.Equal(0d, axis.MinLimit);
    }

    [Fact]
    public void CreateIncomeExpenseBars_NoMonths_ReturnsEmptySeries()
    {
        var model = ChartFactory.CreateIncomeExpenseBars([]);

        Assert.Equal(3, model.Series.Length);
        Assert.Empty(((ColumnSeries<double>)model.Series[0]).Values!);
        Assert.Empty(((LineSeries<double>)model.Series[2]).Values!);
    }

    // ---------- Динамика капитала ----------

    private static readonly IReadOnlyList<NetWorthPointDto> NetWorthPoints =
    [
        new(new DateOnly(2026, 9, 1), 100m),
        new(new DateOnly(2026, 10, 1), 200m),
        new(new DateOnly(2026, 11, 1), 300m)
    ];

    [Fact]
    public void CreateNetWorthLine_CreatesCapitalAndTrendLines()
    {
        var model = ChartFactory.CreateNetWorthLine(NetWorthPoints);

        Assert.Equal(["Капитал", "Тренд"], model.Series.Select(s => s.Name));
        Assert.All(model.Series, s => Assert.IsType<LineSeries<double>>(s));
    }

    [Fact]
    public void CreateNetWorthLine_PutsMonthlyValuesIntoSeries()
    {
        var model = ChartFactory.CreateNetWorthLine(NetWorthPoints);

        Assert.Equal([100d, 200d, 300d], ((LineSeries<double>)model.Series[0]).Values!);
    }

    [Fact]
    public void CreateNetWorthLine_TrendIsLinearTrendOfValues()
    {
        var points = new List<NetWorthPointDto>
        {
            new(new DateOnly(2026, 9, 1), 100m),
            new(new DateOnly(2026, 10, 1), 250m),
            new(new DateOnly(2026, 11, 1), 220m)
        };

        var model = ChartFactory.CreateNetWorthLine(points);

        var expected = TrendCalculator.LinearTrend([100m, 250m, 220m]).Select(v => (double)v);
        Assert.Equal(expected, ((LineSeries<double>)model.Series[1]).Values!);
    }

    [Fact]
    public void CreateNetWorthLine_LabelsMonthsInRussian()
    {
        var model = ChartFactory.CreateNetWorthLine(NetWorthPoints);

        Assert.Equal(["сен", "окт", "ноя"], Assert.Single(model.XAxes).Labels!);
    }

    [Fact]
    public void CreateNetWorthLine_ValueAxisIsNotForcedToZero()
    {
        var model = ChartFactory.CreateNetWorthLine(NetWorthPoints);

        Assert.Null(Assert.Single(model.YAxes).MinLimit);
    }

    [Fact]
    public void CreateNetWorthLine_NoPoints_ReturnsEmptySeries()
    {
        var model = ChartFactory.CreateNetWorthLine([]);

        Assert.Equal(2, model.Series.Length);
        Assert.Empty(((LineSeries<double>)model.Series[0]).Values!);
    }
}