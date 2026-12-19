namespace FinTrack.Domain.Forecasting;

/// <summary>
/// Алгоритм прогноза расходов по одной категории (паттерн Strategy).
/// Работает только с числами, поэтому его можно заменить, не затрагивая работу с базой.
/// </summary>
public interface IForecastStrategy
{
    /// <summary>Название алгоритма для показа пользователю.</summary>
    string Name { get; }

    /// <param name="monthlyAmounts">Расходы категории по завершённым месяцам, от старого к новому.</param>
    /// <returns>Прогноз на следующий месяц в рублях, округлённый до копеек; не меньше нуля.</returns>
    decimal Forecast(IReadOnlyList<decimal> monthlyAmounts);
}