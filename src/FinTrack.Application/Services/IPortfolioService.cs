using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IPortfolioService
{
    /// <summary>Портфели с позициями, вложенными средствами, стоимостью и прибылью (правило 9).</summary>
    Task<IReadOnlyList<PortfolioSummary>> GetSummariesAsync(bool includeArchived, CancellationToken cancellationToken = default);

    Task<PortfolioSummary> CreatePortfolioAsync(CreatePortfolioRequest request, CancellationToken cancellationToken = default);

    Task UpdatePortfolioAsync(UpdatePortfolioRequest request, CancellationToken cancellationToken = default);

    /// <summary>Архивирует портфель и его позиции; во всех позициях остаток должен быть нулевым.</summary>
    Task ArchivePortfolioAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Правило 8: портфель с позициями или целями удалить нельзя.</summary>
    Task DeletePortfolioAsync(int id, CancellationToken cancellationToken = default);

    Task<PositionSummary> CreatePositionAsync(CreatePositionRequest request, CancellationToken cancellationToken = default);

    Task UpdatePositionAsync(UpdatePositionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Ручной ввод текущей цены инструмента.</summary>
    Task SetCurrentPriceAsync(int positionId, decimal price, CancellationToken cancellationToken = default);

    /// <summary>Архивирует позицию, если остаток нулевой.</summary>
    Task ArchivePositionAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Правило 8: позицию со сделками удалить нельзя.</summary>
    Task DeletePositionAsync(int id, CancellationToken cancellationToken = default);
}