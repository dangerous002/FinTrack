using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class AnalyticsService(IUnitOfWorkFactory unitOfWorkFactory) : IAnalyticsService
{
    private const int MonthsForShortPeriod = 6;
    private const int MonthsForYear = 12;

    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;

    public async Task<ExpenseBreakdownDto> GetExpensesByCategoryAsync(Period period, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = _unitOfWorkFactory.Create();

        var expenses = await LoadExpensesAsync(unitOfWork, period, cancellationToken);
        var previousExpenses = await LoadExpensesAsync(unitOfWork, period.Previous(), cancellationToken);
        var categories = (await unitOfWork.Categories.ListAsync(cancellationToken))
            .ToDictionary(c => c.Id);

        var total = expenses.Sum(t => t.Amount);
        var previousTotal = previousExpenses.Sum(t => t.Amount);

        var items = expenses
            .Where(t => t.CategoryId is not null)
            .GroupBy(t => TopLevelId(categories[t.CategoryId!.Value]))
            .Select(group =>
            {
                var category = categories[group.Key];
                var amount = group.Sum(t => t.Amount);
                return new CategoryExpenseDto(
                    category.Id,
                    category.Name,
                    category.Color,
                    amount,
                    amount * 100m / total);
            })
            .OrderByDescending(item => item.Amount)
            .ThenBy(item => item.Name)
            .ToList();

        return new ExpenseBreakdownDto(total, TrendCalculator.PercentChange(previousTotal, total), items);
    }

    public async Task<IReadOnlyList<MonthlyTotalsDto>> GetMonthlyTotalsAsync(Period period, CancellationToken cancellationToken = default)
    {
        // Окно месяцев: последний месяц — тот, на который приходится конец периода.
        var count = period.Kind == PeriodKind.Year ? MonthsForYear : MonthsForShortPeriod;
        var last = Period.Containing(PeriodKind.Month, period.End);
        var first = last.Shift(-(count - 1));

        using var unitOfWork = _unitOfWorkFactory.Create();
        var transactions = await unitOfWork.Transactions.QueryAsync(
            new TransactionFilter(From: first.Start, To: last.End),
            cancellationToken);

        var byMonth = transactions
            .Where(t => t.Type != TransactionType.Transfer)
            .GroupBy(t => new DateOnly(t.Date.Year, t.Date.Month, 1))
            .ToDictionary(g => g.Key);

        var result = new List<MonthlyTotalsDto>(count);
        for (var i = 0; i < count; i++)
        {
            var month = first.Shift(i).Start;
            if (byMonth.TryGetValue(month, out var group))
            {
                result.Add(new MonthlyTotalsDto(
                    month,
                    group.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                    group.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)));
            }
            else
            {
                result.Add(new MonthlyTotalsDto(month, 0m, 0m));
            }
        }

        return result;
    }

    private static async Task<IReadOnlyList<Transaction>> LoadExpensesAsync(IUnitOfWork unitOfWork, Period period, CancellationToken cancellationToken)
        => await unitOfWork.Transactions.QueryAsync(
            new TransactionFilter(From: period.Start, To: period.End, Type: TransactionType.Expense),
            cancellationToken);

    // Подкатегория («Продукты») учитывается в родителе («Питание»).
    private static int TopLevelId(Category category) => category.ParentId ?? category.Id;
}