using System.Globalization;
using FinTrack.Wpf.Converters;

namespace FinTrack.UnitTests.Converters;

public class MoneyConverterTests
{
    [Theory]
    [InlineData("1250000", "1\u00A0250\u00A0000,00\u00A0₽")]
    [InlineData("0", "0,00\u00A0₽")]
    [InlineData("-35180.5", "\u221235\u00A0180,50\u00A0₽")]
    public void FormatMoney_ReturnsTwoDecimalsAndNonBreakingSpaces(string amount, string expected)
    {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        Assert.Equal(expected, MoneyConverter.FormatMoney(value));
    }
}