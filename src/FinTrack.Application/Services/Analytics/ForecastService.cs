using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Forecasting;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class ForecastService(IUnitOfWorkFactory unitOfWorkFactory, IForecastStrategy strategy) : IForecastService
{
    private const int MaxHistoryMonths = 12;

    public async Task<ExpenseForecastDto> GetNextMonthExpensesAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var currentMonth = Period.Containing(PeriodKind.Month, today);
        var nextMonth = currentMonth.Shift(1).Start;
        var lastCompleted = currentMonth.Shift(-1);
        var earliest = currentMonth.Shift(-MaxHistoryMonths);

        using var unitOfWork = unitOfWorkFactory.Create();

        // Только завершённые месяцы: текущий, ещё не законченный, исказил бы среднее.
        var expenses = await unitOfWork.Transactions.QueryAsync(
            new TransactionFilter(From: earliest.Start, To: lastCompleted.End, Type: TransactionType.Expense),
            cancellationToken);
        var categorized = expenses.Where(t => t.CategoryId is not null).ToList();

        if (categorized.Count == 0)
            return new ExpenseForecastDto(nextMonth, 0m, 0m, null, 0, []);

        var categories = (await unitOfWork.Categories.ListAsync(cancellationToken)).ToDictionary(c => c.Id);

        // Ряд месяцев начинается с первого месяца, где вообще были расходы (правило 11: «по имеющимся»).
        var firstMonth = categorized.Min(t => MonthStart(t.Date));
        var months = new List<DateOnly>();
        for (var month = firstMonth; month <= lastCompleted.Start; month = month.AddMonths(1))
            months.Add(month);

        var items = categorized
            .GroupBy(t => TopLevelId(categories[t.CategoryId!.Value]))
            .Select(group =>
            {
                var byMonth = group
                    .GroupBy(t => MonthStart(t.Date))
                    .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

                // Месяц без расходов в категории — это 0, а не пропуск.
                var series = months.Select(month => byMonth.GetValueOrDefault(month)).ToList();

                var category = categories[group.Key];
                return new ForecastItemDto(category.Id, category.Name, category.Color, strategy.Forecast(series));
            })
            .Where(item => item.Amount > 0m)
            .OrderByDescending(item => item.Amount)
            .ThenBy(item => item.Name)
            .ToList();

        var total = items.Sum(item => item.Amount);
        var previousTotal = categorized.Where(t => MonthStart(t.Date) == lastCompleted.Start).Sum(t => t.Amount);

        return new ExpenseForecastDto(
            nextMonth,
            total,
            previousTotal,
            TrendCalculator.PercentChange(previousTotal, total),
            months.Count,
            items);
    }

    private static DateOnly MonthStart(DateOnly date) 
        => new(date.Year, date.Month, 1);

    // Подкатегория («Продукты») учитывается в родителе («Питание»), как в аналитике.
    private static int TopLevelId(Category category) 
        => category.ParentId ?? category.Id;
}