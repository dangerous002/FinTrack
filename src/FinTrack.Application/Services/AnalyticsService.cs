using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class AnalyticsService(IUnitOfWorkFactory unitOfWorkFactory) : IAnalyticsService
{
    // Заглушка: параметр понадобится в реализации (коммит 4).
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;

    public Task<ExpenseBreakdownDto> GetExpensesByCategoryAsync(Period period, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyList<MonthlyTotalsDto>> GetMonthlyTotalsAsync(Period period, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}