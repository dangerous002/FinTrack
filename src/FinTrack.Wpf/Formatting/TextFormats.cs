using System.Globalization;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;

namespace FinTrack.Wpf.Formatting;

/// <summary>Подписи для виджетов: проценты со знаком, изменение в рублях, «к прошлому месяцу».</summary>
public static class TextFormats
{
    private static readonly NumberFormatInfo Numbers = new() { NumberDecimalSeparator = "," };

    /// <summary>«+5,0 %», «−40,0 %», «0,0 %» (неразрывный пробел перед знаком процента).</summary>
    public static string Percent(decimal value)
    {
        var rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            return "0,0\u00A0%";
        }

        // Формат с секциями: положительное со знаком «+», отрицательное с настоящим минусом «−».
        return rounded.ToString("+0.0;\u22120.0", Numbers) + "\u00A0%";
    }

    /// <summary>«+500,00 ₽», «−200,00 ₽», «0,00 ₽».</summary>
    public static string SignedMoney(decimal amount)
        => amount > 0m
            ? "+" + MoneyConverter.FormatMoney(amount)
            : MoneyConverter.FormatMoney(amount);

    /// <summary>«к прошлому месяцу», «к прошлому кварталу», «к прошлому году».</summary>
    public static string ComparedToPrevious(PeriodKind kind) => kind switch
    {
        PeriodKind.Month => "к прошлому месяцу",
        PeriodKind.Quarter => "к прошлому кварталу",
        _ => "к прошлому году"
    };
}