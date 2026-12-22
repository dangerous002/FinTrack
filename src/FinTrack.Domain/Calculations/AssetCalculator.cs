using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.Domain.Calculations;

/// <summary>Стоимость и прибыль от имущества (ТЗ: имущество входит в чистый капитал, продажа даёт прибыль).</summary>
public static class AssetCalculator
{
    /// <summary>Сколько вещь стоила владельцу: покупка плюс дополнительные расходы.</summary>
    public static decimal Cost(Asset asset) => asset.PurchasePrice + asset.ExtraCosts;

    /// <summary>Вклад вещи в капитал сейчас: проданная уже не считается, её цена лежит на счёте.</summary>
    public static decimal CurrentValue(Asset asset)
        => asset.Status == AssetStatus.Sold ? 0m : Cost(asset);

    /// <summary>
    /// Вклад вещи в капитал на дату <paramref name="asOf"/>. Даты покупки у вещи нет, поэтому до продажи
    /// она считается всегда; с даты продажи (включительно) её место занимают деньги на счёте.
    /// </summary>
    public static decimal ValueAt(Asset asset, DateOnly asOf)
    {
        if (asset.Status != AssetStatus.Sold)
            return Cost(asset);

        return asset.SaleDate is DateOnly saleDate && saleDate > asOf ? Cost(asset) : 0m;
    }

    /// <summary>Прибыль (или убыток) от продажи. Для непроданной вещи — <c>null</c>.</summary>
    public static decimal? Profit(Asset asset)
        => asset.Status == AssetStatus.Sold && asset.SalePrice is decimal salePrice
            ? salePrice - Cost(asset)
            : null;

    /// <summary>Прибыль в процентах от стоимости, до 0,1; <c>null</c>, если вещь не продана или стоимость нулевая.</summary>
    public static decimal? ProfitPercent(Asset asset)
    {
        if (Profit(asset) is not decimal profit)
            return null;

        var cost = Cost(asset);
        return cost == 0m ? null : Math.Round(profit / cost * 100m, 1, MidpointRounding.AwayFromZero);
    }
}