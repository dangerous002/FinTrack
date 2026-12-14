using FinTrack.Domain.Enums;
using FinTrack.Wpf.Formatting;

namespace FinTrack.UnitTests.Formatting;

public class TextFormatsTests
{
    [Theory]
    [InlineData(5, "+5,0\u00A0%")]
    [InlineData(-40, "\u221240,0\u00A0%")]
    [InlineData(12.345, "+12,3\u00A0%")]
    [InlineData(-0.5, "\u22120,5\u00A0%")]
    public void Percent_FormatsWithSignAndOneDecimal(double value, string expected)
    {
        Assert.Equal(expected, TextFormats.Percent((decimal)value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.04)]
    [InlineData(-0.04)]
    public void Percent_ValueRoundingToZero_HasNoSign(double value)
    {
        Assert.Equal("0,0\u00A0%", TextFormats.Percent((decimal)value));
    }

    [Fact]
    public void SignedMoney_Positive_HasPlus()
    {
        Assert.Equal("+1\u00A0250,50\u00A0₽", TextFormats.SignedMoney(1250.5m));
    }

    [Fact]
    public void SignedMoney_Negative_HasTypographicMinus()
    {
        Assert.Equal("\u2212200,00\u00A0₽", TextFormats.SignedMoney(-200m));
    }

    [Fact]
    public void SignedMoney_Zero_HasNoSign()
    {
        Assert.Equal("0,00\u00A0₽", TextFormats.SignedMoney(0m));
    }

    [Theory]
    [InlineData(PeriodKind.Month, "к прошлому месяцу")]
    [InlineData(PeriodKind.Quarter, "к прошлому кварталу")]
    [InlineData(PeriodKind.Year, "к прошлому году")]
    public void ComparedToPrevious_NamesThePeriod(PeriodKind kind, string expected)
    {
        Assert.Equal(expected, TextFormats.ComparedToPrevious(kind));
    }

    [Theory]
    [InlineData(1, "янв")]
    [InlineData(11, "ноя")]
    [InlineData(12, "дек")]
    public void ShortMonthName_ReturnsRussianAbbreviation(int month, string expected)
    {
        Assert.Equal(expected, TextFormats.ShortMonthName(month));
    }

    [Fact]
    public void ShortDate_CurrentYear_HasNoYear()
    {
        Assert.Equal("5 ноя", TextFormats.ShortDate(new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 20)));
    }

    [Fact]
    public void ShortDate_OtherYear_HasYear()
    {
        Assert.Equal("5 дек 2025", TextFormats.ShortDate(new DateOnly(2025, 12, 5), new DateOnly(2026, 11, 20)));
    }
}