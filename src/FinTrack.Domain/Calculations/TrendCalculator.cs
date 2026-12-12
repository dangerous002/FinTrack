namespace FinTrack.Domain.Calculations;

/// <summary>Линия тренда и изменение к прошлому периоду (ТЗ п. 4.1.7).</summary>
public static class TrendCalculator
{
    /// <summary>
    /// Значения линии тренда (метод наименьших квадратов) в тех же точках, что и исходный ряд.
    /// </summary>
    public static IReadOnlyList<decimal> LinearTrend(IReadOnlyList<decimal> values)
    {
        var count = values.Count;

        // Одна точка или ни одной: прямую провести нельзя, возвращаем ряд как есть.
        if (count < 2)
            return values.ToArray();

        // Точки по оси X нумеруются 0, 1, 2…, поэтому среднее X известно сразу.
        var meanX = (count - 1) / 2m;
        var meanY = values.Average();

        decimal covariance = 0m; // Σ (x − x̄)(y − ȳ)
        decimal variance = 0m;   // Σ (x − x̄)²
        for (var i = 0; i < count; i++)
        {
            var dx = i - meanX;
            covariance += dx * (values[i] - meanY);
            variance += dx * dx;
        }

        var slope = covariance / variance;
        var intercept = meanY - slope * meanX;

        return Enumerable.Range(0, count)
            .Select(i => intercept + slope * i)
            .ToList();
    }

    /// <summary>
    /// Изменение в процентах: (текущее − прошлое) / |прошлое| · 100.
    /// Если прошлое значение равно нулю, процента нет (<c>null</c>).
    /// </summary>
    public static decimal? PercentChange(decimal previous, decimal current)
    {
        if (previous == 0m)
            return null;

        // Модуль знаменателя: рост с −100 до −50 — это +50 %, а не −50 %.
        return (current - previous) * 100m / Math.Abs(previous);
    }
}