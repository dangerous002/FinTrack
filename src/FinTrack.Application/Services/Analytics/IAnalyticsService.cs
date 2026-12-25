using FinTrack.Application.Dto;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public interface IAnalyticsService
{
    /// <summary>Расходы за период по категориям верхнего уровня.</summary>
    Task<ExpenseBreakdownDto> GetExpensesByCategoryAsync(Period period, CancellationToken cancellationToken = default);

    /// <summary>
    /// Доходы и расходы по месяцам для столбчатой диаграммы. Окно месяцев:
    /// для месяца и квартала — 6 месяцев, последний совпадает с последним месяцем периода;
    /// для года — 12 месяцев этого года. Месяцы по возрастанию, пустые месяцы с нулями.
    /// </summary>
    Task<IReadOnlyList<MonthlyTotalsDto>> GetMonthlyTotalsAsync(Period period, CancellationToken cancellationToken = default);
}