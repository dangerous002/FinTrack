using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IForecastService
{
    /// <summary>
    /// Прогноз расходов на месяц, следующий за месяцем <paramref name="today"/>, по категориям верхнего уровня.
    /// История: завершённые месяцы (не больше 12), начиная с первого месяца, где были расходы.
    /// </summary>
    Task<ExpenseForecastDto> GetNextMonthExpensesAsync(DateOnly today, CancellationToken cancellationToken = default);
}