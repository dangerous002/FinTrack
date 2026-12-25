using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

/// <summary>Новое имущество всегда начинает со статуса «На складе».</summary>
public sealed record CreateAssetRequest(
    string Name,
    AssetGroup Group,
    decimal PurchasePrice,
    decimal ExtraCosts);

/// <summary>Изменение непроданного имущества. Статус меняется отдельными командами.</summary>
public sealed record UpdateAssetRequest(
    int Id,
    string Name,
    AssetGroup Group,
    decimal PurchasePrice,
    decimal ExtraCosts);

/// <summary>Продажа: имущество становится «Проданным», на счёт зачисляется доход.</summary>
public sealed record SellAssetRequest(
    int AssetId, 
    decimal SalePrice, 
    DateOnly Date, 
    int AccountId);

/// <summary>Имущество для показа в списке.</summary>
/// <param name="Cost">Закупочная цена плюс дополнительные расходы.</param>
/// <param name="Profit">Только для проданного: цена продажи минус стоимость.</param>
/// <param name="ProfitPercent">Прибыль в процентах от стоимости; <c>null</c>, если не продано.</param>
public sealed record AssetDto(
    int Id,
    string Name,
    AssetGroup Group,
    decimal PurchasePrice,
    decimal ExtraCosts,
    decimal Cost,
    AssetStatus Status,
    decimal? SalePrice,
    DateOnly? SaleDate,
    int? SaleAccountId,
    string? SaleAccountName,
    decimal? Profit,
    decimal? ProfitPercent);

/// <summary>Сводка для виджета на главной.</summary>
/// <param name="Value">Стоимость имущества «На складе» и «В продаже».</param>
/// <param name="ActiveCount">Сколько вещей ещё не продано.</param>
/// <param name="SoldProfit">Суммарная прибыль (или убыток) по проданному.</param>
public sealed record AssetSummaryDto(
    decimal Value, 
    int ActiveCount, 
    decimal SoldProfit);