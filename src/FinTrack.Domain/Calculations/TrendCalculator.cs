namespace FinTrack.Domain.Calculations;

/// <summary>Линия тренда и изменение к прошлому периоду (ТЗ п. 4.1.7).</summary>
public static class TrendCalculator
{
    /// <summary>
    /// Значения линии тренда (метод наименьших квадратов) в тех же точках, что и исходный ряд.
    /// </summary>
    public static IReadOnlyList<decimal> LinearTrend(IReadOnlyList<decimal> values)
        => throw new NotImplementedException();

    /// <summary>
    /// Изменение в процентах: (текущее − прошлое) / |прошлое| · 100.
    /// Если прошлое значение равно нулю, процента нет (<c>null</c>).
    /// </summary>
    public static decimal? PercentChange(decimal previous, decimal current)
        => throw new NotImplementedException();
}