namespace FinTrack.Domain.Forecasting;

/// <summary>
/// Линейный тренд по последним шести месяцам (метод наименьших квадратов): прямая y = a + b·x
/// продолжается на один месяц вперёд. Отрицательный прогноз заменяется нулём.
/// </summary>
public sealed class TrendForecastStrategy : IForecastStrategy
{
    public const int Window = 6;

    public string Name => "Линейный тренд";

    public decimal Forecast(IReadOnlyList<decimal> monthlyAmounts)
    {
        var points = monthlyAmounts.TakeLast(Window).ToList();
        var n = points.Count;

        if (n == 0)
            return 0m;

        if (n == 1)
            return Math.Round(points[0], 2, MidpointRounding.AwayFromZero);

        // x = 0..n-1 — номера месяцев; находим наклон b и сдвиг a, затем считаем значение при x = n.
        var xMean = (n - 1) / 2m;
        var yMean = points.Average();

        var covariance = 0m;
        var variance = 0m;
        for (var x = 0; x < n; x++)
        {
            covariance += (x - xMean) * (points[x] - yMean);
            variance += (x - xMean) * (x - xMean);
        }

        var slope = covariance / variance;
        var intercept = yMean - slope * xMean;
        var forecast = Math.Max(0m, intercept + slope * n);

        return Math.Round(forecast, 2, MidpointRounding.AwayFromZero);
    }
}