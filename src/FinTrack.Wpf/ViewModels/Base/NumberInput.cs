using System.Globalization;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Ввод чисел в формах: запятая или точка, пробелы допускаются и отбрасываются.</summary>
internal static class NumberInput
{
    private static readonly NumberFormatInfo Format = new() { NumberDecimalSeparator = "," };

    public static bool TryParse(string? text, out decimal value)
    {
        var normalized = (text ?? string.Empty)
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty)
            .Replace('.', ',');

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            Format,
            out value);
    }

    /// <summary>Число для поля ввода: без лишних нулей, до 8 знаков (хватает для криптовалюты).</summary>
    public static string ToText(decimal value) => value.ToString("0.########", Format);
}