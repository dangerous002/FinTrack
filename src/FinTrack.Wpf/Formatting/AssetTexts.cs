using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.Formatting;

/// <summary>Русские названия групп и статусов имущества (общие для списка, форм и фильтров).</summary>
public static class AssetTexts
{
    public static string Group(AssetGroup group) => group switch
    {
        AssetGroup.Electronics => "Электроника",
        AssetGroup.Car => "Автомобиль",
        AssetGroup.RealEstate => "Недвижимость",
        _ => "Прочее"
    };

    public static string Status(AssetStatus status) => status switch
    {
        AssetStatus.InStock => "На складе",
        AssetStatus.ForSale => "В продаже",
        _ => "Продано"
    };
}