using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinTrack.Wpf.Charts;

/// <summary>
/// Цвета и размеры диаграмм. LiveCharts рисует через SkiaSharp, поэтому здесь SKColor,
/// а не WPF-кисти. Первая версия: одна (светлая) палитра; переключение тем — неделя 8.
/// </summary>
public static class ChartTheme
{
    public static readonly SKColor Income = SKColor.Parse("#1B7F4B");   // IncomeBrush
    public static readonly SKColor Expense = SKColor.Parse("#B3261E");  // ExpenseBrush
    public static readonly SKColor Trend = SKColor.Parse("#C25A00");    // TrendBrush
    public static readonly SKColor Text = SKColor.Parse("#5F6A7D");    // TextMutedBrush
    public static readonly SKColor Grid = SKColor.Parse("#E1E5EC");    // BorderBrush
    public static readonly SKColor NetWorth = SKColor.Parse("#2F5FD0");  // акцентный цвет приложения

    public const double DonutInnerRadius = 52;
    public const double DonutRingWidth = 28;
    public const double BarMaxWidth = 24;
    public const double BarCornerRadius = 4;
    public const double TrendLineWidth = 2;

    /// <summary>Новая заливка. Кисть нельзя делить между сериями, поэтому всегда новый экземпляр.</summary>
    public static SolidColorPaint Fill(SKColor color) => new(color);

    public static SolidColorPaint Line(SKColor color, float width) => new(color, width);
}