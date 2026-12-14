using System.Globalization;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinTrack.Wpf.Charts;

/// <summary>Превращает DTO аналитики в серии и оси LiveCharts.</summary>
public static class ChartFactory
{
    // Свои подписи вместо культуры: сокращения месяцев в ru-RU зависят от версии ICU/.NET.
    private static readonly string[] MonthLabels = ["янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек"];

    private static readonly CultureInfo Russian = new("ru-RU");

    public static ISeries[] CreateExpenseDonut(ExpenseBreakdownDto breakdown)
        => breakdown.Categories
            .Select(category => (ISeries)new PieSeries<double>
            {
                Name = category.Name,
                Values = new[] { (double)category.Amount },
                Fill = ChartTheme.Fill(SKColor.Parse(category.Color)),
                InnerRadius = ChartTheme.DonutInnerRadius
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
            Labels = totals.Select(t => MonthLabels[t.Month.Month - 1]).ToArray(),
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
}