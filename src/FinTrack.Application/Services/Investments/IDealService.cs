using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IDealService
{
    /// <summary>Записывает покупку или продажу (правила 1, 3, 6, 7).</summary>
    Task<DealDto> CreateAsync(CreateDealRequest request, CancellationToken cancellationToken = default);

    /// <summary>Сделки по позиции, новые сверху.</summary>
    Task<IReadOnlyList<DealDto>> ListByPositionAsync(int positionId, CancellationToken cancellationToken = default);
}