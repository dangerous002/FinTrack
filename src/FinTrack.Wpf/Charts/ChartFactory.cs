using FinTrack.Application.Dto;
using LiveChartsCore;

namespace FinTrack.Wpf.Charts;

/// <summary>Превращает DTO аналитики в серии и оси LiveCharts.</summary>
public static class ChartFactory
{
    /// <summary>Кольцо расходов: один сектор на категорию, цвет и порядок как в <paramref name="breakdown"/>.</summary>
    public static ISeries[] CreateExpenseDonut(ExpenseBreakdownDto breakdown)
        => throw new NotImplementedException();

    /// <summary>Столбцы «Доходы» и «Расходы» по месяцам и линия линейного тренда доходов.</summary>
    public static BarChartModel CreateIncomeExpenseBars(IReadOnlyList<MonthlyTotalsDto> totals)
        => throw new NotImplementedException();
}