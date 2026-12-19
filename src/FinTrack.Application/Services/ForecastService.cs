using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.Forecasting;

namespace FinTrack.Application.Services;

public sealed class ForecastService : IForecastService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IForecastStrategy _strategy;

    public ForecastService(IUnitOfWorkFactory unitOfWorkFactory, IForecastStrategy strategy)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _strategy = strategy;
    }

    public Task<ExpenseForecastDto> GetNextMonthExpensesAsync(DateOnly today, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}