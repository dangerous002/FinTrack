using System.Globalization;
using System.Windows.Data;

namespace FinTrack.Wpf.Converters;

/// <summary>decimal → «1 250 000,00 ₽» (ТЗ 4.2: два знака после запятой).</summary>
public sealed class MoneyConverter : IValueConverter
{
    private static readonly NumberFormatInfo Numbers = new()
    {
        NumberGroupSeparator = "\u00A0",
        NumberDecimalSeparator = ",",
        NegativeSign = "\u2212"
    };

    public static string FormatMoney(decimal amount)
        => amount.ToString("N2", Numbers) + "\u00A0₽";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is decimal amount ? FormatMoney(amount) : Binding.DoNothing;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}