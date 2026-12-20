using System.Globalization;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Wpf.Formatting;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;

namespace FinTrack.Wpf.Charts;

/// <summary>Превращает DTO аналитики в серии и оси LiveCharts.</summary>
public static class ChartFactory
{
    private static readonly CultureInfo Russian = new("ru-RU");

    public static ISeries[] CreateExpenseDonut(ExpenseBreakdownDto breakdown)
        => breakdown.Categories
            .Select(category => (ISeries)new PieSeries<double>
            {
                Name = category.Name,
                Values = new[] { (double)category.Amount },
                Fill = ChartTheme.Fill(SKColor.Parse(category.Color)),
                InnerRadius = ChartTheme.DonutInnerRadius,
                MaxRadialColumnWidth = ChartTheme.DonutRingWidth,
                HoverPushout = 0
            })
            .ToArray();

    public static BarChartModel CreateIncomeExpenseBars(IReadOnlyList<MonthlyTotalsDto> totals)
    {
        var income = totals.Select(t => (double)t.Income).ToArray();
        var expense = totals.Select(t => (double)t.Expense).ToArray();
        var trend = TrendCalculator
            .LinearTrend(totals.Select(t => t.Income).ToList())
            .Select(v => (double)v)
            .ToArray();

        ISeries[] series =
        [
            new ColumnSeries<double>
            {
                Name = "Доходы",
                Values = income,
                Fill = ChartTheme.Fill(ChartTheme.Income),
                MaxBarWidth = ChartTheme.BarMaxWidth,
                Rx = ChartTheme.BarCornerRadius,
                Ry = ChartTheme.BarCornerRadius
            },
            new ColumnSeries<double>
            {
                Name = "Расходы",
                Values = expense,
                Fill = ChartTheme.Fill(ChartTheme.Expense),
                MaxBarWidth = ChartTheme.BarMaxWidth,
                Rx = ChartTheme.BarCornerRadius,
                Ry = ChartTheme.BarCornerRadius
            },
            new LineSeries<double>
            {
                Name = "Тренд доходов",
                Values = trend,
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0,
                Stroke = ChartTheme.Line(ChartTheme.Trend, (float)ChartTheme.TrendLineWidth)
            }
        ];

        var xAxis = new Axis
        {
            Labels = totals.Select(t => TextFormats.ShortMonthName(t.Month.Month)).ToArray(),
            LabelsPaint = ChartTheme.Fill(ChartTheme.Text)
        };

        var yAxis = new Axis
        {
            MinLimit = 0,
            Labeler = value => value.ToString("N0", Russian),
            LabelsPaint = ChartTheme.Fill(ChartTheme.Text),
            SeparatorsPaint = ChartTheme.Line(ChartTheme.Grid, 1)
        };

        return new BarChartModel(series, [xAxis], [yAxis]);
    }

    /// <summary>Динамика чистого капитала по месяцам и её линия тренда.</summary>
    public static LineChartModel CreateNetWorthLine(IReadOnlyList<NetWorthPointDto> points)
    {
        var values = points.Select(p => p.Value).ToList();
        var actual = values.Select(v => (double)v).ToArray();
        var trend = TrendCalculator.LinearTrend(values).Select(v => (double)v).ToArray();

        ISeries[] series =
        [
            new LineSeries<double>
            {
                Name = "Капитал",
                Values = actual,
                Stroke = ChartTheme.Line(ChartTheme.NetWorth, 3),
                // Полупрозрачная заливка под линией: график читается как «площадь» капитала.
                Fill = ChartTheme.Fill(ChartTheme.NetWorth.WithAlpha(32)),
                GeometrySize = 7,
                LineSmoothness = 0
            },
            new LineSeries<double>
            {
                Name = "Тренд",
                Values = trend,
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0,
                Stroke = ChartTheme.Line(ChartTheme.Trend, (float)ChartTheme.TrendLineWidth)
            }
        ];

        var xAxis = new Axis
        {
            Labels = points.Select(p => TextFormats.ShortMonthName(p.Month.Month)).ToArray(),
            LabelsPaint = ChartTheme.Fill(ChartTheme.Text)
        };

        // В отличие от столбцов, нуль не фиксируем: капитал может быть отрицательным,
        // а при больших значениях ось «от нуля» сплющила бы изменения.
        var yAxis = new Axis
        {
            Labeler = value => value.ToString("N0", Russian),
            LabelsPaint = ChartTheme.Fill(ChartTheme.Text),
            SeparatorsPaint = ChartTheme.Line(ChartTheme.Grid, 1)
        };

        return new LineChartModel(series, [xAxis], [yAxis]);
    }
}