using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IAssetService
{
    /// <summary>Сначала не проданное (по названию), затем проданное (последние продажи выше).</summary>
    Task<IReadOnlyList<AssetDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AssetSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>Создаёт имущество со статусом «На складе» и возвращает его Id.</summary>
    Task<int> CreateAsync(CreateAssetRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateAssetRequest request, CancellationToken cancellationToken = default);

    /// <summary>«На складе» ⇄ «В продаже». Проданное менять нельзя.</summary>
    Task SetForSaleAsync(int id, bool forSale, CancellationToken cancellationToken = default);

    /// <summary>Продаёт имущество и зачисляет доход на счёт одной атомарной операцией.</summary>
    Task SellAsync(SellAssetRequest request, CancellationToken cancellationToken = default);

    /// <summary>Удаляет непроданное имущество. По проданному есть доход, поэтому оно остаётся.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}