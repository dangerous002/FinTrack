using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Пункт фильтра: подпись и значение; <c>null</c> значит «все».</summary>
public sealed record AssetFilterOption<T>(string Caption, T? Value) where T : struct;

/// <summary>Имущество на экране: готовые тексты и признаки статуса.</summary>
public sealed class AssetItem(AssetDto asset, DateOnly today)
{
    public AssetDto Asset { get; } = asset;

    public string Name => Asset.Name;

    public string GroupText => AssetTexts.Group(Asset.Group);

    public string StatusText => AssetTexts.Status(Asset.Status);

    public bool IsForSale => Asset.Status == AssetStatus.ForSale;

    public bool IsSold => Asset.Status == AssetStatus.Sold;

    /// <summary>Проданное имущество финально: менять, возвращать и удалять его нельзя.</summary>
    public bool CanChange => !IsSold;

    public string ToggleText => IsForSale ? "Вернуть на склад" : "В продажу";

    /// <summary>Закупочная цена плюс дополнительные расходы.</summary>
    public string CostText => MoneyConverter.FormatMoney(Asset.Cost);

    public string PurchaseText => Asset.ExtraCosts > 0m
        ? $"Закупка {MoneyConverter.FormatMoney(Asset.PurchasePrice)} + расходы {MoneyConverter.FormatMoney(Asset.ExtraCosts)}"
        : $"Закупка {MoneyConverter.FormatMoney(Asset.PurchasePrice)}";

    /// <summary>«Продано 10 ноя за … · счёт «Карта»»; для непроданного пусто.</summary>
    public string SaleText
    {
        get
        {
            if (Asset is not { SalePrice: { } price, SaleDate: { } date })
                return string.Empty;

            var text = $"Продано {TextFormats.ShortDate(date, today)} за {MoneyConverter.FormatMoney(price)}";
            return Asset.SaleAccountName is { } account ? $"{text} · счёт «{account}»" : text;
        }
    }

    /// <summary>«+15 000,00 ₽ (+14,3 %)»; для непроданного пусто.</summary>
    public string ProfitText
    {
        get
        {
            if (Asset.Profit is not { } profit)
                return string.Empty;

            return Asset.ProfitPercent is { } percent
                ? $"{TextFormats.SignedMoney(profit)} ({TextFormats.Percent(percent)})"
                : TextFormats.SignedMoney(profit);
        }
    }

    public bool IsProfit => Asset.Profit > 0m;

    public bool IsLoss => Asset.Profit < 0m;
}