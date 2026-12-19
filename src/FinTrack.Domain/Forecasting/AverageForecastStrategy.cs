namespace FinTrack.Domain.Forecasting;

/// <summary>Правило 11: среднее за три последних завершённых месяца; если месяцев меньше, среднее по имеющимся.</summary>
public sealed class AverageForecastStrategy : IForecastStrategy
{
    public const int Window = 3;

    public string Name => "Среднее за 3 месяца";

    public decimal Forecast(IReadOnlyList<decimal> monthlyAmounts)
    {
        if (monthlyAmounts.Count == 0)
            return 0m;

        var average = monthlyAmounts.TakeLast(Window).Average();
        return Math.Round(average, 2, MidpointRounding.AwayFromZero);
    }
}