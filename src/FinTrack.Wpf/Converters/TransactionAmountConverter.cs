using System.Globalization;
using System.Windows.Data;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.Converters;

/// <summary>
/// Сумма операции со знаком для таблицы: «+» у дохода, «−» у расхода, у перевода без знака.
/// Принимает два значения: сумму (decimal) и тип операции (TransactionType).
/// </summary>
public sealed class TransactionAmountConverter : IMultiValueConverter
{
    // Формат «1 250,00 ₽» уже есть в MoneyConverter, не дублируем его.
    private static readonly MoneyConverter Money = new();

    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [decimal amount, TransactionType type])
            return string.Empty;

        var text = Money.Convert(Math.Abs(amount), typeof(string), parameter, culture)?.ToString()
                   ?? string.Empty;

        return type switch
        {
            TransactionType.Income => "+" + text,
            TransactionType.Expense => "\u2212" + text, // настоящий минус, как в MoneyConverter
            _ => text
        };
    }

    public object?[]? ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}