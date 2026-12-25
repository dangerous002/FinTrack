using FinTrack.Wpf.Charts;
using SkiaSharp;

namespace FinTrack.UnitTests.Charts;

public class ChartThemeTests
{
    [Fact]
    public void WithoutApplication_UsesLightPalette()
    {
        // В тестах приложения нет, поэтому Refresh ничего не меняет и действует светлая палитра.
        ChartTheme.Refresh();

        Assert.Equal(SKColor.Parse("#1B7F4B"), ChartTheme.Income);
        Assert.Equal(SKColor.Parse("#B3261E"), ChartTheme.Expense);
        Assert.Equal(SKColor.Parse("#2F5FD0"), ChartTheme.NetWorth);
    }

    [Fact]
    public void ToSkColor_KeepsChannelsAndAlpha()
    {
        var color = System.Windows.Media.Color.FromArgb(0x80, 0x1B, 0x7F, 0x4B);

        Assert.Equal(new SKColor(0x1B, 0x7F, 0x4B, 0x80), ChartTheme.ToSkColor(color));
    }

    [Fact]
    public void ChartPaints_AreNewInstancesWithThemeColors()
    {
        ChartTheme.Refresh();

        var first = ChartTheme.CreateLegendTextPaint();
        var second = ChartTheme.CreateLegendTextPaint();

        Assert.NotSame(first, second);          // одну краску нельзя отдавать двум диаграммам
        Assert.Equal(SKColor.Parse("#44505F"), first.Color);
    }
}