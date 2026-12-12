using System.Globalization;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;

namespace FinTrack.UnitTests.Converters;

public class TransactionAmountConverterTests
{
    private readonly TransactionAmountConverter _converter = new();

    [Fact]
    public void Convert_Income_AddsPlus()
    {
        var result = Convert(1250.5m, TransactionType.Income);

        Assert.Equal("+" + Money(1250.5m), result);
    }

    [Fact]
    public void Convert_Expense_AddsMinus()
    {
        var result = Convert(1250.5m, TransactionType.Expense);

        Assert.Equal("\u2212" + Money(1250.5m), result);
    }

    [Fact]
    public void Convert_Transfer_HasNoSign()
    {
        var result = Convert(300m, TransactionType.Transfer);

        Assert.Equal(Money(300m), result);
    }

    [Fact]
    public void Convert_UnsetValues_ReturnsEmptyString()
    {
        var result = _converter.Convert(
            [System.Windows.DependencyProperty.UnsetValue, System.Windows.DependencyProperty.UnsetValue],
            typeof(string),
            null,
            CultureInfo.InvariantCulture);

        Assert.Equal(string.Empty, result);
    }

    private object? Convert(decimal amount, TransactionType type)
        => _converter.Convert([amount, type], typeof(string), null, CultureInfo.InvariantCulture);

    private static string Money(decimal amount)
        => new MoneyConverter().Convert(amount, typeof(string), null, CultureInfo.InvariantCulture)?.ToString() ?? string.Empty;
}